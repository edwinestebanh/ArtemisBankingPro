namespace Domain.Entities;

public class Loan
{
    public int Id { get; set; }
    public string Number { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public decimal Rate { get; set; }
    public int Months { get; set; }
    public decimal Debt { get; set; }
    public decimal MonthlyPayment { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public List<Installment> Installments { get; set; } = new();
}