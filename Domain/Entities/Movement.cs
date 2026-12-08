namespace Domain.Entities;

public class Movement
{
    public int Id { get; set; }
    public int AccountId { get; set; }
    public Account Account { get; set; } = null!;
    public string Type { get; set; } = string.Empty;
    public string Operation { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string Status { get; set; } = "Aprobada";
    public string? UserId { get; set; }
    public string Reference { get; set; } = Guid.NewGuid().ToString("N");
    public string Description { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}