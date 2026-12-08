namespace WebApp.Models;

public class ClaimEvent
{
    public DateTime Date { get; set; } = DateTime.Now;
    public string Description { get; set; } = string.Empty;
}
