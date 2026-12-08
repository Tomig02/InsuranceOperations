using System.Text;
using WebApp.Models;

namespace WebApp.Services;

internal static class ClaimConsolePrinter
{
    public static void Print(Claim claim)
    {
        var insuredClient = claim.InsuredClient
            ?? throw new InvalidOperationException(
                "Cannot print a claim without an insured client.");
        var insuredPolicy = claim.InsuredPolicy
            ?? throw new InvalidOperationException(
                "Cannot print a claim without an insured policy.");

        var output = new StringBuilder();

        output.AppendLine();
        output.AppendLine("================ CLAIM SUBMITTED ================");
        output.AppendLine($"Claim number : {claim.ClaimNumber}");
        output.AppendLine($"Claim id     : {claim.Id}");
        output.AppendLine($"Insurance no : {claim.InsuranceNumber}");
        output.AppendLine($"Date         : {claim.Date:yyyy-MM-dd}");
        output.AppendLine($"Status       : {claim.Status}");
        output.AppendLine($"Created      : {claim.CreatedAt.ToLocalTime():yyyy-MM-dd HH:mm:ss}");
        output.AppendLine();
        output.AppendLine("INSURED");
        AppendParty(output, insuredClient, insuredPolicy);
        output.AppendLine();
        output.AppendLine("THIRD PARTY");

        if (claim.ThirdPartyClient is null || claim.ThirdPartyPolicy is null)
        {
            output.AppendLine("  None");
        }
        else
        {
            AppendParty(output, claim.ThirdPartyClient, claim.ThirdPartyPolicy);
        }

        output.AppendLine();
        output.AppendLine("INCIDENT");
        output.AppendLine($"  Main road       : {claim.MainRoad}");
        output.AppendLine($"  Reference roads : {claim.ReferenceRoads}");
        output.AppendLine($"  Description     : {claim.Description}");
        output.AppendLine();
        output.AppendLine("EVENTS");

        if (claim.Events.Count == 0)
        {
            output.AppendLine("  (none)");
        }
        else
        {
            foreach (var claimEvent in claim.Events)
            {
                output.AppendLine(
                    $"  - {claimEvent.Date:yyyy-MM-dd HH:mm} | {claimEvent.Description}");
            }
        }

        output.AppendLine("=================================================");

        Console.WriteLine(output.ToString());
    }

    private static void AppendParty(StringBuilder output, Client client, Policy policy)
    {
        output.AppendLine($"  Client  : {client.Name} {client.Surname} ({client.GovernmentId})");
        output.AppendLine($"            {client.Email} | {client.PhoneNumber}");
        output.AppendLine($"  Policy  : {policy.PolicyNumber} | {policy.Company} | {policy.Coverage}");
        output.AppendLine($"  Vehicle : {policy.InsuredVehicle.LicensePlate} | " +
                          $"{policy.InsuredVehicle.Brand} {policy.InsuredVehicle.Model} " +
                          $"({policy.InsuredVehicle.Year})");
    }
}
