using System.ComponentModel.DataAnnotations;
namespace Application.Models;

public record LoginInput([Required] string UserName, [Required] string Password);
public record TokenInput([Required] string Token);
public record ResetRequest([Required] string UserName);
public record ResetInput([Required] string UserId, [Required] string Token, [Required] string Password, [Required] string ConfirmPassword);
public record UserInput([Required] string FirstName, [Required] string LastName, [Required] string Identification, [Required, EmailAddress] string Email, [Required] string UserName, [Required] string Password, [Required] string ConfirmPassword, string? Role, decimal InitialAmount = 0);
public record EditInput([Required] string FirstName, [Required] string LastName, [Required] string Identification, [Required, EmailAddress] string Email, [Required] string UserName, string? Password, string? ConfirmPassword, decimal AdditionalAmount = 0);
public record StatusInput([Required] bool? IsActive);
public record LoanInput([Required] string ClientId, decimal CapitalAmount, int TermInMonths, decimal AnnualInterestRate, bool ConfirmHighRisk = false);
public record RateInput([Required] decimal? AnnualInterestRate);
public record CardInput([Required] string ClientId, decimal CreditLimit);
public record LimitInput(decimal CreditLimit);
public record SavingsInput([Required] string ClientId, decimal InitialBalance);
public record CommerceInput([Required] string Name, string? Description, [Required, EmailAddress] string Email, [Required] string PhoneNumber, [Required] string Rnc);
public record PayInput([Required, RegularExpression("^[0-9]{16}$")] string CardNumber, [Required, RegularExpression("^(0[1-9]|1[0-2])$")] string MonthExpirationCard, [Required, RegularExpression("^[0-9]{4}$")] string YearExpirationCard, [Required, RegularExpression("^[0-9]{3}$")] string Cvc, decimal TransactionAmount);
public record ApiResult(int Status, object? Data = null);
public class ApiError(int status, string message) : Exception(message) { public int Status { get; } = status; }