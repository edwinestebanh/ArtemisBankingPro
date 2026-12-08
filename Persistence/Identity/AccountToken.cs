namespace Persistence.Identity;

public class AccountToken
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string Hash { get; set; } = string.Empty;
    public string Purpose { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ExpiresAt { get; set; }
    public bool Used { get; set; }
}