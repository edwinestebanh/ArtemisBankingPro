namespace Domain.Entities;

public class Beneficiary
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public int AccountId { get; set; }
    public Account Account { get; set; } = null!;
}