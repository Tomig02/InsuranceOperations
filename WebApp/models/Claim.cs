namespace WebApp.Models;

public class Claim : Entity
{
    public Client? InsuredClient { get; set; }
    public Policy? InsuredPolicy { get; set; }

    public Client? ThirdPartyClient { get; set; }
    public Policy? ThirdPartyPolicy { get; set; }

    public string InsuranceNumber { get; set; } = string.Empty;
    public string ClaimNumber { get; set; } = string.Empty;
    public DateOnly Date { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    public string MainRoad { get; set; } = string.Empty;
    public string ReferenceRoads { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    public List<ClaimEvent> Events { get; set; } = [];
    public ClaimStatus Status { get; set; } = ClaimStatus.Draft;
}
