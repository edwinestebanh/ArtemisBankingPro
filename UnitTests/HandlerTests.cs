using Application.Interfaces;
using Application.Models;
using Application.Services;
using FluentValidation;
using Xunit;

namespace UnitTests;

public class HandlerTests
{
    [Fact]
    public async Task LoginCommandCallsService()
    {
        var service = new TestService();
        var body = new LoginInput("admin", "Demo2026!");
        var request = new LoginCommand(body);
        var result = await new LoginCommandHandler(service).Handle(request, CancellationToken.None);
        Assert.Equal("Login", service.Method);
        Assert.Equal(new object?[] { body }, service.Args);
        Assert.Same(service.Result, result);
    }

    [Fact]
    public async Task ConfirmCommandCallsService()
    {
        var service = new TestService();
        var body = new TokenInput("demo-token");
        var request = new ConfirmCommand(body);
        var result = await new ConfirmCommandHandler(service).Handle(request, CancellationToken.None);
        Assert.Equal("Confirm", service.Method);
        Assert.Equal(new object?[] { body }, service.Args);
        Assert.Same(service.Result, result);
    }

    [Fact]
    public async Task GetResetTokenCommandCallsService()
    {
        var service = new TestService();
        var body = new ResetRequest("admin");
        var request = new GetResetTokenCommand(body);
        var result = await new GetResetTokenCommandHandler(service).Handle(request, CancellationToken.None);
        Assert.Equal("GetResetToken", service.Method);
        Assert.Equal(new object?[] { body }, service.Args);
        Assert.Same(service.Result, result);
    }

    [Fact]
    public async Task ResetPasswordCommandCallsService()
    {
        var service = new TestService();
        var body = new ResetInput("user1", "demo-token", "Demo2026!", "Demo2026!");
        var request = new ResetPasswordCommand(body);
        var result = await new ResetPasswordCommandHandler(service).Handle(request, CancellationToken.None);
        Assert.Equal("ResetPassword", service.Method);
        Assert.Equal(new object?[] { body }, service.Args);
        Assert.Same(service.Result, result);
    }

    [Fact]
    public async Task UsersQueryCallsService()
    {
        var service = new TestService();
        var request = new UsersQuery(2, 10, "Cliente");
        var result = await new UsersQueryHandler(service).Handle(request, CancellationToken.None);
        Assert.Equal("Users", service.Method);
        Assert.Equal(new object?[] { 2, 10, "Cliente" }, service.Args);
        Assert.Same(service.Result, result);
    }

    [Fact]
    public async Task CommerceUsersQueryCallsService()
    {
        var service = new TestService();
        var request = new CommerceUsersQuery(2, 10);
        var result = await new CommerceUsersQueryHandler(service).Handle(request, CancellationToken.None);
        Assert.Equal("CommerceUsers", service.Method);
        Assert.Equal(new object?[] { 2, 10 }, service.Args);
        Assert.Same(service.Result, result);
    }

    [Fact]
    public async Task UserDetailQueryCallsService()
    {
        var service = new TestService();
        var request = new UserDetailQuery("user1");
        var result = await new UserDetailQueryHandler(service).Handle(request, CancellationToken.None);
        Assert.Equal("UserDetail", service.Method);
        Assert.Equal(new object?[] { "user1" }, service.Args);
        Assert.Same(service.Result, result);
    }

    [Fact]
    public async Task CreateUserCommandCallsService()
    {
        var service = new TestService();
        var body = new UserInput("Ana", "Demo", "12345678901", "ana@example.invalid", "ana", "Demo2026!", "Demo2026!", "Cliente", 10m);
        var request = new CreateUserCommand(body);
        var result = await new CreateUserCommandHandler(service).Handle(request, CancellationToken.None);
        Assert.Equal("CreateUser", service.Method);
        Assert.Equal(new object?[] { body }, service.Args);
        Assert.Same(service.Result, result);
    }

    [Fact]
    public async Task CreateCommerceUserCommandCallsService()
    {
        var service = new TestService();
        var body = new UserInput("Ana", "Demo", "12345678901", "ana@example.invalid", "ana", "Demo2026!", "Demo2026!", "Cliente", 10m);
        var request = new CreateCommerceUserCommand(7, body);
        var result = await new CreateCommerceUserCommandHandler(service).Handle(request, CancellationToken.None);
        Assert.Equal("CreateCommerceUser", service.Method);
        Assert.Equal(new object?[] { 7, body }, service.Args);
        Assert.Same(service.Result, result);
    }

    [Fact]
    public async Task EditUserCommandCallsService()
    {
        var service = new TestService();
        var body = new EditInput("Ana", "Demo", "12345678901", "ana@example.invalid", "ana", null, null, 10m);
        var request = new EditUserCommand("user1", body);
        var result = await new EditUserCommandHandler(service).Handle(request, CancellationToken.None);
        Assert.Equal("EditUser", service.Method);
        Assert.Equal(new object?[] { "user1", body }, service.Args);
        Assert.Same(service.Result, result);
    }

    [Fact]
    public async Task UserStatusCommandCallsService()
    {
        var service = new TestService();
        var body = new StatusInput(true);
        var request = new UserStatusCommand("user1", body);
        var result = await new UserStatusCommandHandler(service).Handle(request, CancellationToken.None);
        Assert.Equal("UserStatus", service.Method);
        Assert.Equal(new object?[] { "user1", body }, service.Args);
        Assert.Same(service.Result, result);
    }

    [Fact]
    public async Task LoansQueryCallsService()
    {
        var service = new TestService();
        var request = new LoansQuery(2, 10, "activos", "12345678901");
        var result = await new LoansQueryHandler(service).Handle(request, CancellationToken.None);
        Assert.Equal("Loans", service.Method);
        Assert.Equal(new object?[] { 2, 10, "activos", "12345678901" }, service.Args);
        Assert.Same(service.Result, result);
    }

    [Fact]
    public async Task LoanDetailQueryCallsService()
    {
        var service = new TestService();
        var request = new LoanDetailQuery(9);
        var result = await new LoanDetailQueryHandler(service).Handle(request, CancellationToken.None);
        Assert.Equal("LoanDetail", service.Method);
        Assert.Equal(new object?[] { 9 }, service.Args);
        Assert.Same(service.Result, result);
    }

    [Fact]
    public async Task CreateLoanCommandCallsService()
    {
        var service = new TestService();
        var body = new LoanInput("user1", 1000m, 12, 12m);
        var request = new CreateLoanCommand(body);
        var result = await new CreateLoanCommandHandler(service).Handle(request, CancellationToken.None);
        Assert.Equal("CreateLoan", service.Method);
        Assert.Equal(new object?[] { body }, service.Args);
        Assert.Same(service.Result, result);
    }

    [Fact]
    public async Task LoanRateCommandCallsService()
    {
        var service = new TestService();
        var body = new RateInput(12m);
        var request = new LoanRateCommand(9, body);
        var result = await new LoanRateCommandHandler(service).Handle(request, CancellationToken.None);
        Assert.Equal("LoanRate", service.Method);
        Assert.Equal(new object?[] { 9, body }, service.Args);
        Assert.Same(service.Result, result);
    }

    [Fact]
    public async Task CardsQueryCallsService()
    {
        var service = new TestService();
        var request = new CardsQuery(2, 10, "activos", "12345678901");
        var result = await new CardsQueryHandler(service).Handle(request, CancellationToken.None);
        Assert.Equal("Cards", service.Method);
        Assert.Equal(new object?[] { 2, 10, "activos", "12345678901" }, service.Args);
        Assert.Same(service.Result, result);
    }

    [Fact]
    public async Task CardDetailQueryCallsService()
    {
        var service = new TestService();
        var request = new CardDetailQuery(9);
        var result = await new CardDetailQueryHandler(service).Handle(request, CancellationToken.None);
        Assert.Equal("CardDetail", service.Method);
        Assert.Equal(new object?[] { 9 }, service.Args);
        Assert.Same(service.Result, result);
    }

    [Fact]
    public async Task CreateCardCommandCallsService()
    {
        var service = new TestService();
        var body = new CardInput("user1", 1000m);
        var request = new CreateCardCommand(body);
        var result = await new CreateCardCommandHandler(service).Handle(request, CancellationToken.None);
        Assert.Equal("CreateCard", service.Method);
        Assert.Equal(new object?[] { body }, service.Args);
        Assert.Same(service.Result, result);
    }

    [Fact]
    public async Task CardLimitCommandCallsService()
    {
        var service = new TestService();
        var body = new LimitInput(1000m);
        var request = new CardLimitCommand(9, body);
        var result = await new CardLimitCommandHandler(service).Handle(request, CancellationToken.None);
        Assert.Equal("CardLimit", service.Method);
        Assert.Equal(new object?[] { 9, body }, service.Args);
        Assert.Same(service.Result, result);
    }

    [Fact]
    public async Task CancelCardCommandCallsService()
    {
        var service = new TestService();
        var request = new CancelCardCommand(9);
        var result = await new CancelCardCommandHandler(service).Handle(request, CancellationToken.None);
        Assert.Equal("CancelCard", service.Method);
        Assert.Equal(new object?[] { 9 }, service.Args);
        Assert.Same(service.Result, result);
    }

    [Fact]
    public async Task SavingsQueryCallsService()
    {
        var service = new TestService();
        var request = new SavingsQuery(2, 10, "activos", "12345678901", "Principal");
        var result = await new SavingsQueryHandler(service).Handle(request, CancellationToken.None);
        Assert.Equal("Savings", service.Method);
        Assert.Equal(new object?[] { 2, 10, "activos", "12345678901", "Principal" }, service.Args);
        Assert.Same(service.Result, result);
    }

    [Fact]
    public async Task CreateSavingsCommandCallsService()
    {
        var service = new TestService();
        var body = new SavingsInput("user1", 100m);
        var request = new CreateSavingsCommand(body);
        var result = await new CreateSavingsCommandHandler(service).Handle(request, CancellationToken.None);
        Assert.Equal("CreateSavings", service.Method);
        Assert.Equal(new object?[] { body }, service.Args);
        Assert.Same(service.Result, result);
    }

    [Fact]
    public async Task AccountTransactionsQueryCallsService()
    {
        var service = new TestService();
        var request = new AccountTransactionsQuery("100000001", 2, 10);
        var result = await new AccountTransactionsQueryHandler(service).Handle(request, CancellationToken.None);
        Assert.Equal("AccountTransactions", service.Method);
        Assert.Equal(new object?[] { "100000001", 2, 10 }, service.Args);
        Assert.Same(service.Result, result);
    }

    [Fact]
    public async Task CancelSavingsCommandCallsService()
    {
        var service = new TestService();
        var request = new CancelSavingsCommand("100000001");
        var result = await new CancelSavingsCommandHandler(service).Handle(request, CancellationToken.None);
        Assert.Equal("CancelSavings", service.Method);
        Assert.Equal(new object?[] { "100000001" }, service.Args);
        Assert.Same(service.Result, result);
    }

    [Fact]
    public async Task CommercesQueryCallsService()
    {
        var service = new TestService();
        var request = new CommercesQuery(2, 10, "activos");
        var result = await new CommercesQueryHandler(service).Handle(request, CancellationToken.None);
        Assert.Equal("Commerces", service.Method);
        Assert.Equal(new object?[] { 2, 10, "activos" }, service.Args);
        Assert.Same(service.Result, result);
    }

    [Fact]
    public async Task CommerceDetailQueryCallsService()
    {
        var service = new TestService();
        var request = new CommerceDetailQuery(9);
        var result = await new CommerceDetailQueryHandler(service).Handle(request, CancellationToken.None);
        Assert.Equal("CommerceDetail", service.Method);
        Assert.Equal(new object?[] { 9 }, service.Args);
        Assert.Same(service.Result, result);
    }

    [Fact]
    public async Task CreateCommerceCommandCallsService()
    {
        var service = new TestService();
        var body = new CommerceInput("Tienda", "Local", "demo@example.invalid", "8095550100", "101999999");
        var request = new CreateCommerceCommand(body);
        var result = await new CreateCommerceCommandHandler(service).Handle(request, CancellationToken.None);
        Assert.Equal("CreateCommerce", service.Method);
        Assert.Equal(new object?[] { body }, service.Args);
        Assert.Same(service.Result, result);
    }

    [Fact]
    public async Task EditCommerceCommandCallsService()
    {
        var service = new TestService();
        var body = new CommerceInput("Tienda", "Local", "demo@example.invalid", "8095550100", "101999999");
        var request = new EditCommerceCommand(9, body);
        var result = await new EditCommerceCommandHandler(service).Handle(request, CancellationToken.None);
        Assert.Equal("EditCommerce", service.Method);
        Assert.Equal(new object?[] { 9, body }, service.Args);
        Assert.Same(service.Result, result);
    }

    [Fact]
    public async Task CommerceStatusCommandCallsService()
    {
        var service = new TestService();
        var body = new StatusInput(true);
        var request = new CommerceStatusCommand(9, body);
        var result = await new CommerceStatusCommandHandler(service).Handle(request, CancellationToken.None);
        Assert.Equal("CommerceStatus", service.Method);
        Assert.Equal(new object?[] { 9, body }, service.Args);
        Assert.Same(service.Result, result);
    }

    [Fact]
    public async Task PayTransactionsQueryCallsService()
    {
        var service = new TestService();
        var request = new PayTransactionsQuery(7, 2, 10);
        var result = await new PayTransactionsQueryHandler(service).Handle(request, CancellationToken.None);
        Assert.Equal("PayTransactions", service.Method);
        Assert.Equal(new object?[] { 7, 2, 10 }, service.Args);
        Assert.Same(service.Result, result);
    }

    [Fact]
    public async Task ProcessPaymentCommandCallsService()
    {
        var service = new TestService();
        var body = new PayInput("0000000000004242", "12", "2029", "123", 250m);
        var request = new ProcessPaymentCommand(7, body);
        var result = await new ProcessPaymentCommandHandler(service).Handle(request, CancellationToken.None);
        Assert.Equal("ProcessPayment", service.Method);
        Assert.Equal(new object?[] { 7, body }, service.Args);
        Assert.Same(service.Result, result);
    }

    [Fact]
    public async Task InvalidRequestDoesNotReachHandler()
    {
        var behavior = new ValidationBehavior<LoginCommand, ApiResult>(new IValidator<LoginCommand>[] { new ApiValidator<LoginCommand>() });
        var called = false;
        await Assert.ThrowsAsync<FluentValidation.ValidationException>(() => behavior.Handle(new LoginCommand(new LoginInput("admin", "")), () => { called = true; return Task.FromResult(new ApiResult(200)); }, CancellationToken.None));
        Assert.False(called);
    }

    [Fact]
    public async Task ValidRequestReachesHandler()
    {
        var behavior = new ValidationBehavior<LoginCommand, ApiResult>(new IValidator<LoginCommand>[] { new ApiValidator<LoginCommand>() });
        var expected = new ApiResult(200);
        var result = await behavior.Handle(new LoginCommand(new LoginInput("admin", "Demo2026!")), () => Task.FromResult(expected), CancellationToken.None);
        Assert.Same(expected, result);
    }

    private sealed class TestService : IApiService
    {
        public string Method { get; private set; } = "";
        public object?[] Args { get; private set; } = Array.Empty<object?>();
        public ApiResult Result { get; } = new(200);
        private Task<ApiResult> Record(string method, params object?[] args)
        {
            Method = method;
            Args = args;
            return Task.FromResult(Result);
        }

        public Task<ApiResult> Login(LoginInput body) => Record(nameof(Login), body);
        public Task<ApiResult> Confirm(TokenInput body) => Record(nameof(Confirm), body);
        public Task<ApiResult> GetResetToken(ResetRequest body) => Record(nameof(GetResetToken), body);
        public Task<ApiResult> ResetPassword(ResetInput body) => Record(nameof(ResetPassword), body);
        public Task<ApiResult> Users(int page, int pageSize, string? role) => Record(nameof(Users), page, pageSize, role);
        public Task<ApiResult> CommerceUsers(int page, int pageSize) => Record(nameof(CommerceUsers), page, pageSize);
        public Task<ApiResult> UserDetail(string id) => Record(nameof(UserDetail), id);
        public Task<ApiResult> CreateUser(UserInput body) => Record(nameof(CreateUser), body);
        public Task<ApiResult> CreateCommerceUser(int commerceId, UserInput body) => Record(nameof(CreateCommerceUser), commerceId, body);
        public Task<ApiResult> EditUser(string id, EditInput body) => Record(nameof(EditUser), id, body);
        public Task<ApiResult> UserStatus(string id, StatusInput body) => Record(nameof(UserStatus), id, body);
        public Task<ApiResult> Loans(int page, int pageSize, string? status, string? identification) => Record(nameof(Loans), page, pageSize, status, identification);
        public Task<ApiResult> LoanDetail(int id) => Record(nameof(LoanDetail), id);
        public Task<ApiResult> CreateLoan(LoanInput body) => Record(nameof(CreateLoan), body);
        public Task<ApiResult> LoanRate(int id, RateInput body) => Record(nameof(LoanRate), id, body);
        public Task<ApiResult> Cards(int page, int pageSize, string? status, string? identification) => Record(nameof(Cards), page, pageSize, status, identification);
        public Task<ApiResult> CardDetail(int id) => Record(nameof(CardDetail), id);
        public Task<ApiResult> CreateCard(CardInput body) => Record(nameof(CreateCard), body);
        public Task<ApiResult> CardLimit(int id, LimitInput body) => Record(nameof(CardLimit), id, body);
        public Task<ApiResult> CancelCard(int id) => Record(nameof(CancelCard), id);
        public Task<ApiResult> Savings(int page, int pageSize, string? status, string? identification, string? type) => Record(nameof(Savings), page, pageSize, status, identification, type);
        public Task<ApiResult> CreateSavings(SavingsInput body) => Record(nameof(CreateSavings), body);
        public Task<ApiResult> AccountTransactions(string accountNumber, int page, int pageSize) => Record(nameof(AccountTransactions), accountNumber, page, pageSize);
        public Task<ApiResult> CancelSavings(string accountNumber) => Record(nameof(CancelSavings), accountNumber);
        public Task<ApiResult> Commerces(int page, int pageSize, string? status) => Record(nameof(Commerces), page, pageSize, status);
        public Task<ApiResult> CommerceDetail(int id) => Record(nameof(CommerceDetail), id);
        public Task<ApiResult> CreateCommerce(CommerceInput body) => Record(nameof(CreateCommerce), body);
        public Task<ApiResult> EditCommerce(int id, CommerceInput body) => Record(nameof(EditCommerce), id, body);
        public Task<ApiResult> CommerceStatus(int id, StatusInput body) => Record(nameof(CommerceStatus), id, body);
        public Task<ApiResult> PayTransactions(int commerceId, int page, int pageSize) => Record(nameof(PayTransactions), commerceId, page, pageSize);
        public Task<ApiResult> ProcessPayment(int commerceId, PayInput body) => Record(nameof(ProcessPayment), commerceId, body);
    }
}