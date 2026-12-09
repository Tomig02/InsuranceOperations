namespace WebApp.Models;

public class Policy : Entity
{
    public string PolicyNumber { get; set; } = string.Empty;
    public string Company { get; set; } = string.Empty;
    public string Coverage { get; set; } = string.Empty;

    public Vehicle InsuredVehicle { get; set; } = new();
}
