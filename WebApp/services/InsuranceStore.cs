using WebApp.Models;

namespace WebApp.Services;

public sealed class InsuranceStore
{
    public StoreSet<Client> Clients { get; } = new();
    public StoreSet<Policy> Policies { get; } = new();
    public StoreSet<Vehicle> Vehicles { get; } = new();
    public StoreSet<Claim> Claims { get; } = new();

    public IReadOnlyList<Client> SearchClients(string? query)
    {
        var clients = Clients.All;

        if (string.IsNullOrWhiteSpace(query))
        {
            return clients;
        }

        var term = query.Trim();

        return clients
            .Where(client =>
                client.GovernmentId.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                client.Surname.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                client.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                client.Email.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                client.PhoneNumber.Contains(term, StringComparison.OrdinalIgnoreCase))
            .ToList();
    }

    public Client? FindClientByGovernmentId(string governmentId)
    {
        if (string.IsNullOrWhiteSpace(governmentId))
        {
            return null;
        }

        var term = governmentId.Trim();

        return Clients.All.FirstOrDefault(client =>
            string.Equals(client.GovernmentId, term, StringComparison.OrdinalIgnoreCase));
    }

    public IReadOnlyList<Policy> GetPolicies(Guid clientId)
    {
        var client = Clients.Get(clientId);
        return client?.Policies.ToList() ?? [];
    }

    public Policy? FindPolicyByNumber(string policyNumber)
    {
        if (string.IsNullOrWhiteSpace(policyNumber))
        {
            return null;
        }

        var term = policyNumber.Trim();

        return Policies.All.FirstOrDefault(policy =>
            string.Equals(policy.PolicyNumber, term, StringComparison.OrdinalIgnoreCase));
    }

    public Client SaveClient(Client client)
    {
        ArgumentNullException.ThrowIfNull(client);

        if (client.Id == Guid.Empty)
        {
            var existing = FindClientByGovernmentId(client.GovernmentId);
            if (existing is not null)
            {
                return existing;
            }
        }

        return Clients.Save(client);
    }

    public Policy SavePolicy(Client client, Policy policy)
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(policy);

        if (client.Id == Guid.Empty)
        {
            client = SaveClient(client);
        }

        Vehicles.Save(policy.InsuredVehicle);
        Policies.Save(policy);

        if (!client.Policies.Contains(policy))
        {
            client.Policies.Add(policy);
        }

        return policy;
    }

    public Claim SaveClaim(Claim claim)
    {
        ArgumentNullException.ThrowIfNull(claim);
        return Claims.Save(claim);
    }
}
