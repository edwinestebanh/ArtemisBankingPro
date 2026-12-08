using Application.Models;
using MediatR;
namespace WebAPI.Services;

public class LoginCommandHandler(ApiService service) : IRequestHandler<LoginCommand,ApiResult>
{
    public Task<ApiResult> Handle(LoginCommand request, CancellationToken cancellationToken) => service.Login(request.Body);
}

public class ConfirmCommandHandler(ApiService service) : IRequestHandler<ConfirmCommand,ApiResult>
{
    public Task<ApiResult> Handle(ConfirmCommand request, CancellationToken cancellationToken) => service.Confirm(request.Body);
}

public class GetResetTokenCommandHandler(ApiService service) : IRequestHandler<GetResetTokenCommand,ApiResult>
{
    public Task<ApiResult> Handle(GetResetTokenCommand request, CancellationToken cancellationToken) => service.GetResetToken(request.Body);
}

public class ResetPasswordCommandHandler(ApiService service) : IRequestHandler<ResetPasswordCommand,ApiResult>
{
    public Task<ApiResult> Handle(ResetPasswordCommand request, CancellationToken cancellationToken) => service.ResetPassword(request.Body);
}

public class UsersQueryHandler(ApiService service) : IRequestHandler<UsersQuery,ApiResult>
{
    public Task<ApiResult> Handle(UsersQuery request, CancellationToken cancellationToken) => service.Users(request.Page, request.PageSize, request.Role);
}

public class CommerceUsersQueryHandler(ApiService service) : IRequestHandler<CommerceUsersQuery,ApiResult>
{
    public Task<ApiResult> Handle(CommerceUsersQuery request, CancellationToken cancellationToken) => service.CommerceUsers(request.Page, request.PageSize);
}

public class UserDetailQueryHandler(ApiService service) : IRequestHandler<UserDetailQuery,ApiResult>
{
    public Task<ApiResult> Handle(UserDetailQuery request, CancellationToken cancellationToken) => service.UserDetail(request.Id);
}

public class CreateUserCommandHandler(ApiService service) : IRequestHandler<CreateUserCommand,ApiResult>
{
    public Task<ApiResult> Handle(CreateUserCommand request, CancellationToken cancellationToken) => service.CreateUser(request.Body);
}

public class CreateCommerceUserCommandHandler(ApiService service) : IRequestHandler<CreateCommerceUserCommand,ApiResult>
{
    public Task<ApiResult> Handle(CreateCommerceUserCommand request, CancellationToken cancellationToken) => service.CreateCommerceUser(request.CommerceId, request.Body);
}

public class EditUserCommandHandler(ApiService service) : IRequestHandler<EditUserCommand,ApiResult>
{
    public Task<ApiResult> Handle(EditUserCommand request, CancellationToken cancellationToken) => service.EditUser(request.Id, request.Body);
}

public class UserStatusCommandHandler(ApiService service) : IRequestHandler<UserStatusCommand,ApiResult>
{
    public Task<ApiResult> Handle(UserStatusCommand request, CancellationToken cancellationToken) => service.UserStatus(request.Id, request.Body);
}

public class LoansQueryHandler(ApiService service) : IRequestHandler<LoansQuery,ApiResult>
{
    public Task<ApiResult> Handle(LoansQuery request, CancellationToken cancellationToken) => service.Loans(request.Page, request.PageSize, request.Status, request.Identification);
}

public class LoanDetailQueryHandler(ApiService service) : IRequestHandler<LoanDetailQuery,ApiResult>
{
    public Task<ApiResult> Handle(LoanDetailQuery request, CancellationToken cancellationToken) => service.LoanDetail(request.Id);
}

public class CreateLoanCommandHandler(ApiService service) : IRequestHandler<CreateLoanCommand,ApiResult>
{
    public Task<ApiResult> Handle(CreateLoanCommand request, CancellationToken cancellationToken) => service.CreateLoan(request.Body);
}

public class LoanRateCommandHandler(ApiService service) : IRequestHandler<LoanRateCommand,ApiResult>
{
    public Task<ApiResult> Handle(LoanRateCommand request, CancellationToken cancellationToken) => service.LoanRate(request.Id, request.Body);
}

public class CardsQueryHandler(ApiService service) : IRequestHandler<CardsQuery,ApiResult>
{
    public Task<ApiResult> Handle(CardsQuery request, CancellationToken cancellationToken) => service.Cards(request.Page, request.PageSize, request.Status, request.Identification);
}

public class CardDetailQueryHandler(ApiService service) : IRequestHandler<CardDetailQuery,ApiResult>
{
    public Task<ApiResult> Handle(CardDetailQuery request, CancellationToken cancellationToken) => service.CardDetail(request.Id);
}

public class CreateCardCommandHandler(ApiService service) : IRequestHandler<CreateCardCommand,ApiResult>
{
    public Task<ApiResult> Handle(CreateCardCommand request, CancellationToken cancellationToken) => service.CreateCard(request.Body);
}

public class CardLimitCommandHandler(ApiService service) : IRequestHandler<CardLimitCommand,ApiResult>
{
    public Task<ApiResult> Handle(CardLimitCommand request, CancellationToken cancellationToken) => service.CardLimit(request.Id, request.Body);
}

public class CancelCardCommandHandler(ApiService service) : IRequestHandler<CancelCardCommand,ApiResult>
{
    public Task<ApiResult> Handle(CancelCardCommand request, CancellationToken cancellationToken) => service.CancelCard(request.Id);
}

public class SavingsQueryHandler(ApiService service) : IRequestHandler<SavingsQuery,ApiResult>
{
    public Task<ApiResult> Handle(SavingsQuery request, CancellationToken cancellationToken) => service.Savings(request.Page, request.PageSize, request.Status, request.Identification, request.Type);
}

public class CreateSavingsCommandHandler(ApiService service) : IRequestHandler<CreateSavingsCommand,ApiResult>
{
    public Task<ApiResult> Handle(CreateSavingsCommand request, CancellationToken cancellationToken) => service.CreateSavings(request.Body);
}

public class AccountTransactionsQueryHandler(ApiService service) : IRequestHandler<AccountTransactionsQuery,ApiResult>
{
    public Task<ApiResult> Handle(AccountTransactionsQuery request, CancellationToken cancellationToken) => service.AccountTransactions(request.AccountNumber, request.Page, request.PageSize);
}

public class CancelSavingsCommandHandler(ApiService service) : IRequestHandler<CancelSavingsCommand,ApiResult>
{
    public Task<ApiResult> Handle(CancelSavingsCommand request, CancellationToken cancellationToken) => service.CancelSavings(request.AccountNumber);
}

public class CommercesQueryHandler(ApiService service) : IRequestHandler<CommercesQuery,ApiResult>
{
    public Task<ApiResult> Handle(CommercesQuery request, CancellationToken cancellationToken) => service.Commerces(request.Page, request.PageSize, request.Status);
}

public class CommerceDetailQueryHandler(ApiService service) : IRequestHandler<CommerceDetailQuery,ApiResult>
{
    public Task<ApiResult> Handle(CommerceDetailQuery request, CancellationToken cancellationToken) => service.CommerceDetail(request.Id);
}

public class CreateCommerceCommandHandler(ApiService service) : IRequestHandler<CreateCommerceCommand,ApiResult>
{
    public Task<ApiResult> Handle(CreateCommerceCommand request, CancellationToken cancellationToken) => service.CreateCommerce(request.Body);
}

public class EditCommerceCommandHandler(ApiService service) : IRequestHandler<EditCommerceCommand,ApiResult>
{
    public Task<ApiResult> Handle(EditCommerceCommand request, CancellationToken cancellationToken) => service.EditCommerce(request.Id, request.Body);
}

public class CommerceStatusCommandHandler(ApiService service) : IRequestHandler<CommerceStatusCommand,ApiResult>
{
    public Task<ApiResult> Handle(CommerceStatusCommand request, CancellationToken cancellationToken) => service.CommerceStatus(request.Id, request.Body);
}

public class PayTransactionsQueryHandler(ApiService service) : IRequestHandler<PayTransactionsQuery,ApiResult>
{
    public Task<ApiResult> Handle(PayTransactionsQuery request, CancellationToken cancellationToken) => service.PayTransactions(request.CommerceId, request.Page, request.PageSize);
}

public class ProcessPaymentCommandHandler(ApiService service) : IRequestHandler<ProcessPaymentCommand,ApiResult>
{
    public Task<ApiResult> Handle(ProcessPaymentCommand request, CancellationToken cancellationToken) => service.ProcessPayment(request.CommerceId, request.Body);
}