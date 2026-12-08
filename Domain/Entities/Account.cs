namespace Domain.Entities;

public class Account
{
    public int Id { get; set; }
    public string Number { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public bool IsMain { get; set; }
    public bool IsActive { get; set; } = true;
    public decimal Balance { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public List<Movement> Movements { get; set; } = new();
}