using WebApp.Models;

namespace WebApp.Services;

public sealed class ClaimWorkflow
{
    private readonly InsuranceStore _store;
    private readonly SemaphoreSlim _commitGate = new(1, 1);

    public ClaimWorkflow(InsuranceStore store)
    {
        _store = store;
    }

    public Claim StartDraft()
    {
        var claim = new Claim { Status = ClaimStatus.Draft };
        return _store.SaveClaim(claim);
    }

    public Claim? GetDraft(Guid claimId)
    {
        var claim = _store.Claims.Get(claimId);
        return claim?.Status == ClaimStatus.Draft ? claim : null;
    }

    public IReadOnlyList<Claim> GetDrafts()
    {
        return _store.Claims.All
            .Where(claim => claim.Status == ClaimStatus.Draft)
            .OrderByDescending(claim => claim.UpdatedAt)
            .ToList();
    }

    public Claim SaveDraft(Claim claim)
    {
        ArgumentNullException.ThrowIfNull(claim);

        if (claim.Status != ClaimStatus.Draft)
        {
            throw new InvalidOperationException(
                "A committed claim can no longer be edited as a draft.");
        }

        return _store.SaveClaim(claim);
    }

    public bool DiscardDraft(Guid claimId)
    {
        var claim = GetDraft(claimId);
        return claim is not null && _store.Claims.Remove(claimId);
    }

    public IReadOnlyList<string> Validate(Claim claim)
    {
        ArgumentNullException.ThrowIfNull(claim);

        var errors = new List<string>();

        ValidateParty(claim.InsuredClient, claim.InsuredPolicy, "Insured", errors);

        var hasThirdPartyClient = claim.ThirdPartyClient is not null;
        var hasThirdPartyPolicy = claim.ThirdPartyPolicy is not null;

        if (hasThirdPartyClient != hasThirdPartyPolicy)
        {
            errors.Add("Third party requires both a client and a policy, or neither.");
        }
        else if (hasThirdPartyClient && hasThirdPartyPolicy)
        {
            ValidateParty(claim.ThirdPartyClient, claim.ThirdPartyPolicy, "Third party", errors);

            var insuredIdentity = GetIdentity(claim.InsuredClient);
            var thirdPartyIdentity = GetIdentity(claim.ThirdPartyClient);

            if (insuredIdentity is not null &&
                thirdPartyIdentity is not null &&
                string.Equals(insuredIdentity, thirdPartyIdentity, StringComparison.OrdinalIgnoreCase))
            {
                errors.Add("The third party must be different from the insured client.");
            }

            ValidateNewPolicyNumbersAreDistinct(claim, errors);
        }

        ValidateDetails(claim, errors);

        return errors;
    }

    public async Task<ClaimResult> CommitAsync(Guid claimId)
    {
        await _commitGate.WaitAsync();

        try
        {
            var claim = _store.Claims.Get(claimId);
            if (claim is null)
            {
                return ClaimResult.Failed($"Claim {claimId} was not found.");
            }

            if (claim.Status != ClaimStatus.Draft)
            {
                return ClaimResult.Succeeded(claim);
            }

            var errors = Validate(claim);
            if (errors.Count > 0)
            {
                return ClaimResult.Failed(errors);
            }

            var insured = ResolveParty(claim.InsuredClient!, claim.InsuredPolicy!);
            claim.InsuredClient = insured.Client;
            claim.InsuredPolicy = insured.Policy;

            if (claim.ThirdPartyClient is not null && claim.ThirdPartyPolicy is not null)
            {
                var thirdParty = ResolveParty(claim.ThirdPartyClient, claim.ThirdPartyPolicy);
                claim.ThirdPartyClient = thirdParty.Client;
                claim.ThirdPartyPolicy = thirdParty.Policy;
            }

            if (string.IsNullOrWhiteSpace(claim.ClaimNumber))
            {
                claim.ClaimNumber =
                    $"CLM-{DateTime.Now:yyyyMMdd}-{claim.Id.ToString("N")[..6].ToUpperInvariant()}";
            }

            claim.Status = ClaimStatus.Submitted;
            _store.SaveClaim(claim);
            ClaimConsolePrinter.Print(claim);

            return ClaimResult.Succeeded(claim);
        }
        catch (Exception exception)
        {
            return ClaimResult.Failed(
                $"The claim could not be committed: {exception.Message}");
        }
        finally
        {
            _commitGate.Release();
        }
    }

    private void ValidateParty(
        Client? client,
        Policy? policy,
        string label,
        List<string> errors)
    {
        if (client is null)
        {
            errors.Add($"{label}: client is required.");
        }
        else if (client.Id != Guid.Empty)
        {
            if (_store.Clients.Get(client.Id) is null)
            {
                errors.Add($"{label}: the selected client was not found.");
            }
        }
        else
        {
            Require(client.GovernmentId, $"{label} client government ID", errors);
            Require(client.Surname, $"{label} client surname", errors);
            Require(client.Name, $"{label} client name", errors);
            Require(client.Email, $"{label} client email", errors);
            Require(client.PhoneNumber, $"{label} client phone number", errors);
        }

        if (policy is null)
        {
            errors.Add($"{label}: policy is required.");
        }
        else if (policy.Id != Guid.Empty)
        {
            var existing = _store.Policies.Get(policy.Id);

            if (existing is null)
            {
                errors.Add($"{label}: the selected policy was not found.");
            }
            else if (client is not null && client.Id == Guid.Empty)
            {
                errors.Add($"{label}: a new client cannot have an existing policy.");
            }
            else if (client is not null && !client.Policies.Any(item => item.Id == policy.Id))
            {
                errors.Add($"{label}: the selected policy does not belong to the selected client.");
            }
        }
        else
        {
            Require(policy.PolicyNumber, $"{label} policy number", errors);
            Require(policy.Company, $"{label} policy company", errors);
            Require(policy.Coverage, $"{label} policy coverage", errors);

            if (!string.IsNullOrWhiteSpace(policy.PolicyNumber) &&
                _store.FindPolicyByNumber(policy.PolicyNumber) is not null)
            {
                errors.Add(
                    $"{label}: a policy with number '{policy.PolicyNumber.Trim()}' already exists.");
            }

            Require(policy.InsuredVehicle.LicensePlate, $"{label} vehicle license plate", errors);
            Require(policy.InsuredVehicle.Brand, $"{label} vehicle brand", errors);
            Require(policy.InsuredVehicle.Model, $"{label} vehicle model", errors);
            Require(policy.InsuredVehicle.Year, $"{label} vehicle year", errors);
        }
    }

    private static void ValidateDetails(Claim claim, List<string> errors)
    {
        Require(claim.InsuranceNumber, "Insurance number", errors);

        if (claim.Date == default)
        {
            errors.Add("Claim date is required.");
        }
        else if (claim.Date > DateOnly.FromDateTime(DateTime.Today))
        {
            errors.Add("Claim date cannot be in the future.");
        }

        Require(claim.MainRoad, "Main road", errors);
        Require(claim.Description, "Description", errors);

        for (var index = 0; index < claim.Events.Count; index++)
        {
            var claimEvent = claim.Events[index];

            if (claimEvent.Date == default)
            {
                errors.Add($"Event {index + 1}: date is required.");
            }

            Require(claimEvent.Description, $"Event {index + 1} description", errors);
        }
    }

    private static void ValidateNewPolicyNumbersAreDistinct(Claim claim, List<string> errors)
    {
        if (claim.InsuredPolicy is null || claim.ThirdPartyPolicy is null)
        {
            return;
        }

        // Only newly created policies need a distinct number; existing policies
        // are already stored and covered by the identity/ownership checks.
        if (claim.InsuredPolicy.Id != Guid.Empty && claim.ThirdPartyPolicy.Id != Guid.Empty)
        {
            return;
        }

        var insuredPolicyNumber = claim.InsuredPolicy.PolicyNumber;
        var thirdPartyPolicyNumber = claim.ThirdPartyPolicy.PolicyNumber;

        if (!string.IsNullOrWhiteSpace(insuredPolicyNumber) &&
            !string.IsNullOrWhiteSpace(thirdPartyPolicyNumber) &&
            string.Equals(
                insuredPolicyNumber.Trim(),
                thirdPartyPolicyNumber.Trim(),
                StringComparison.OrdinalIgnoreCase))
        {
            errors.Add(
                "Insured and third-party new policies cannot use the same policy number.");
        }
    }

    private static void Require(string? value, string label, List<string> errors)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            errors.Add($"{label} is required.");
        }
    }

    private string? GetIdentity(Client? client)
    {
        if (client is null)
        {
            return null;
        }

        if (client.Id != Guid.Empty)
        {
            return _store.Clients.Get(client.Id)?.GovernmentId;
        }

        return client.GovernmentId;
    }

    private (Client Client, Policy Policy) ResolveParty(Client client, Policy policy)
    {
        var resolvedClient = client.Id == Guid.Empty
            ? _store.SaveClient(client)
            : _store.Clients.Get(client.Id)
                ?? throw new InvalidOperationException($"Client {client.Id} was not found.");

        Policy resolvedPolicy;

        if (policy.Id == Guid.Empty)
        {
            resolvedPolicy = _store.SavePolicy(resolvedClient, policy);
        }
        else
        {
            resolvedPolicy = _store.Policies.Get(policy.Id)
                ?? throw new InvalidOperationException($"Policy {policy.Id} was not found.");

            if (!resolvedClient.Policies.Any(item => item.Id == resolvedPolicy.Id))
            {
                throw new InvalidOperationException(
                    $"Policy {resolvedPolicy.Id} does not belong to client {resolvedClient.Id}.");
            }
        }

        return (resolvedClient, resolvedPolicy);
    }
}
