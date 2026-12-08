namespace Domain.Entities;

public class Card
{
    public int Id { get; set; }
    public string Number { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public string CvcHash { get; set; } = string.Empty;
    public DateTime Expiration { get; set; }
    public decimal Limit { get; set; }
    public decimal Debt { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public List<Consumption> Consumptions { get; set; } = new();
}