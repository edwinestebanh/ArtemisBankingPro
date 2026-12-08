using MediatR;
using FluentValidation;
using System.ComponentModel.DataAnnotations;
namespace Application.Models;

public interface IApiInput { object? Input { get; } }
public interface IPageInput { int Page { get; } int PageSize { get; } }
public class ApiValidator<T> : AbstractValidator<T> where T : notnull
{
    public ApiValidator()
    {
        RuleFor(x=>x).Custom((value, context)=>
        {
            if(value is IApiInput request && request.Input != null)
            {
                var errors=new List<System.ComponentModel.DataAnnotations.ValidationResult>();
                System.ComponentModel.DataAnnotations.Validator.TryValidateObject(request.Input,new System.ComponentModel.DataAnnotations.ValidationContext(request.Input),errors,true);
                foreach(var constructor in request.Input.GetType().GetConstructors())
{
    foreach(var parameter in constructor.GetParameters())
    {
        var property = request.Input.GetType().GetProperty(parameter.Name!);

        if(property == null) continue;

        var attributes = parameter.GetCustomAttributes(typeof(ValidationAttribute), true).Cast<ValidationAttribute>();

        var validation = new System.ComponentModel.DataAnnotations.ValidationContext(request.Input)
        {
            MemberName = property.Name
        };

        System.ComponentModel.DataAnnotations.Validator.TryValidateValue(
            property.GetValue(request.Input),
            validation,
            errors,
            attributes
        );
    }
}

foreach(var error in errors) context.AddFailure(error.ErrorMessage ?? "Datos invalidos.");
                switch(request.Input)
                {
                    case UserInput u when u.Password!=u.ConfirmPassword || u.InitialAmount<0: context.AddFailure("Contrasenas o monto invalidos."); break;
                    case EditInput u when u.AdditionalAmount<0 || (!string.IsNullOrEmpty(u.Password) && u.Password!=u.ConfirmPassword): context.AddFailure("Contrasenas o monto invalidos."); break;
                    case LoanInput l when l.CapitalAmount<=0 || l.AnnualInterestRate<0 || l.TermInMonths<6 || l.TermInMonths>60 || l.TermInMonths%6!=0: context.AddFailure("Datos del prestamo invalidos.");break;
                    case CardInput c when c.CreditLimit<=0: context.AddFailure("Limite invalido.");break;
                    case LimitInput c when c.CreditLimit<=0: context.AddFailure("Limite invalido.");break;
                    case SavingsInput s when s.InitialBalance<0: context.AddFailure("Balance invalido.");break;
                    case RateInput r when r.AnnualInterestRate<0: context.AddFailure("Tasa invalida.");break;
                    case PayInput p when p.TransactionAmount<=0: context.AddFailure("Monto invalido.");break;
                    case ResetInput r when r.Password!=r.ConfirmPassword: context.AddFailure("Las contrasenas deben coincidir.");break;
                }
            }
            if(value is IPageInput page && (page.Page<1 || page.PageSize<1 || page.PageSize>20)) context.AddFailure("Paginacion invalida.");
        });
    }
}
public class ValidationBehavior<TRequest,TResponse>(IEnumerable<IValidator<TRequest>> validators) : IPipelineBehavior<TRequest,TResponse> where TRequest:notnull
{
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        var failures=(await Task.WhenAll(validators.Select(v=>v.ValidateAsync(request,cancellationToken)))).SelectMany(x=>x.Errors).ToArray();
        if(failures.Length>0) throw new FluentValidation.ValidationException(failures);
        return await next();
    }
}

public record LoginCommand(LoginInput Body) : IRequest<ApiResult>, IApiInput { public object? Input => Body; }

public record ConfirmCommand(TokenInput Body) : IRequest<ApiResult>, IApiInput { public object? Input => Body; }

public record GetResetTokenCommand(ResetRequest Body) : IRequest<ApiResult>, IApiInput { public object? Input => Body; }

public record ResetPasswordCommand(ResetInput Body) : IRequest<ApiResult>, IApiInput { public object? Input => Body; }

public record UsersQuery(int Page, int PageSize, string? Role) : IRequest<ApiResult>, IPageInput;

public record CommerceUsersQuery(int Page, int PageSize) : IRequest<ApiResult>, IPageInput;

public record UserDetailQuery(string Id) : IRequest<ApiResult>;

public record CreateUserCommand(UserInput Body) : IRequest<ApiResult>, IApiInput { public object? Input => Body; }

public record CreateCommerceUserCommand(int CommerceId, UserInput Body) : IRequest<ApiResult>, IApiInput { public object? Input => Body; }

public record EditUserCommand(string Id, EditInput Body) : IRequest<ApiResult>, IApiInput { public object? Input => Body; }

public record UserStatusCommand(string Id, StatusInput Body) : IRequest<ApiResult>, IApiInput { public object? Input => Body; }

public record LoansQuery(int Page, int PageSize, string? Status, string? Identification) : IRequest<ApiResult>, IPageInput;

public record LoanDetailQuery(int Id) : IRequest<ApiResult>;

public record CreateLoanCommand(LoanInput Body) : IRequest<ApiResult>, IApiInput { public object? Input => Body; }

public record LoanRateCommand(int Id, RateInput Body) : IRequest<ApiResult>, IApiInput { public object? Input => Body; }

public record CardsQuery(int Page, int PageSize, string? Status, string? Identification) : IRequest<ApiResult>, IPageInput;

public record CardDetailQuery(int Id) : IRequest<ApiResult>;

public record CreateCardCommand(CardInput Body) : IRequest<ApiResult>, IApiInput { public object? Input => Body; }

public record CardLimitCommand(int Id, LimitInput Body) : IRequest<ApiResult>, IApiInput { public object? Input => Body; }

public record CancelCardCommand(int Id) : IRequest<ApiResult>;

public record SavingsQuery(int Page, int PageSize, string? Status, string? Identification, string? Type) : IRequest<ApiResult>, IPageInput;

public record CreateSavingsCommand(SavingsInput Body) : IRequest<ApiResult>, IApiInput { public object? Input => Body; }

public record AccountTransactionsQuery(string AccountNumber, int Page, int PageSize) : IRequest<ApiResult>, IPageInput;

public record CancelSavingsCommand(string AccountNumber) : IRequest<ApiResult>;

public record CommercesQuery(int Page, int PageSize, string? Status) : IRequest<ApiResult>, IPageInput;

public record CommerceDetailQuery(int Id) : IRequest<ApiResult>;

public record CreateCommerceCommand(CommerceInput Body) : IRequest<ApiResult>, IApiInput { public object? Input => Body; }

public record EditCommerceCommand(int Id, CommerceInput Body) : IRequest<ApiResult>, IApiInput { public object? Input => Body; }

public record CommerceStatusCommand(int Id, StatusInput Body) : IRequest<ApiResult>, IApiInput { public object? Input => Body; }

public record PayTransactionsQuery(int CommerceId, int Page, int PageSize) : IRequest<ApiResult>, IPageInput;

public record ProcessPaymentCommand(int CommerceId, PayInput Body) : IRequest<ApiResult>, IApiInput { public object? Input => Body; }
