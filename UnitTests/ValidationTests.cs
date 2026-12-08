using Application.Models;
using Xunit;

namespace UnitTests;

public class ValidationTests
{
    private static bool Valid<T>(T value) where T : notnull => new ApiValidator<T>().Validate(value).IsValid;

    [Fact]
    public void LoginRequiresPassword() => Assert.False(Valid(new LoginCommand(new LoginInput("admin", ""))));

    [Fact]
    public void LoginAcceptsFields() => Assert.True(Valid(new LoginCommand(new LoginInput("admin", "Demo2026!"))));

    [Fact]
    public void ConfirmationRequiresToken() => Assert.False(Valid(new ConfirmCommand(new TokenInput(""))));

    [Fact]
    public void ResetRequiresMatchingPasswords() => Assert.False(Valid(new ResetPasswordCommand(new ResetInput("1", "token", "abc", "xyz"))));

    [Fact]
    public void UserRequiresMatchingPasswords() => Assert.False(Valid(new CreateUserCommand(new UserInput("Ana", "Demo", "123", "ana@example.invalid", "ana", "abc", "xyz", "Cliente"))));

    [Fact]
    public void UserPageSizeLimited() => Assert.False(Valid(new UsersQuery(1, 21, null)));

    [Fact]
    public void LoanRequiresValidTerm() => Assert.False(Valid(new CreateLoanCommand(new LoanInput("1", 1000m, 7, 12m))));

    [Fact]
    public void LoanAcceptsValidTerms() => Assert.True(Valid(new CreateLoanCommand(new LoanInput("1", 1000m, 12, 12m))));

    [Fact]
    public void CardRequiresPositiveLimit() => Assert.False(Valid(new CreateCardCommand(new CardInput("1", 0m))));

    [Fact]
    public void SavingsRejectsNegativeBalance() => Assert.False(Valid(new CreateSavingsCommand(new SavingsInput("1", -1m))));

    [Fact]
    public void CommerceRequiresValidEmail() => Assert.False(Valid(new CreateCommerceCommand(new CommerceInput("Tienda", null, "invalido", "8095550100", "123456789"))));

    [Fact]
    public void PaymentRequiresValidCardData() => Assert.False(Valid(new ProcessPaymentCommand(1, new PayInput("123", "15", "2029", "12", 100m))));

    [Fact]
    public void PaymentRequiresPositiveAmount() => Assert.False(Valid(new ProcessPaymentCommand(1, new PayInput("1234567890123456", "05", "2029", "123", 0m))));
}