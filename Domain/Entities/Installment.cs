namespace Domain.Entities;

public class Installment
{
    public int Id { get; set; }
    public int LoanId { get; set; }
    public Loan Loan { get; set; } = null!;
    public int Number { get; set; }
    public DateTime DueDate { get; set; }
    public decimal Principal { get; set; }
    public decimal Interest { get; set; }
    public decimal Amount { get; set; }
    public decimal Paid { get; set; }
    public decimal RemainingPrincipal { get; set; }
}