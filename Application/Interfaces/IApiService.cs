using Application.Models;

namespace Application.Interfaces;

public interface IApiService
{
    Task<ApiResult> Login(LoginInput body);
    Task<ApiResult> Confirm(TokenInput body);
    Task<ApiResult> GetResetToken(ResetRequest body);
    Task<ApiResult> ResetPassword(ResetInput body);
    Task<ApiResult> Users(int page, int pageSize, string? role);
    Task<ApiResult> CommerceUsers(int page, int pageSize);
    Task<ApiResult> UserDetail(string id);
    Task<ApiResult> CreateUser(UserInput body);
    Task<ApiResult> CreateCommerceUser(int commerceId, UserInput body);
    Task<ApiResult> EditUser(string id, EditInput body);
    Task<ApiResult> UserStatus(string id, StatusInput body);
    Task<ApiResult> Loans(int page, int pageSize, string? status, string? identification);
    Task<ApiResult> LoanDetail(int id);
    Task<ApiResult> CreateLoan(LoanInput body);
    Task<ApiResult> LoanRate(int id, RateInput body);
    Task<ApiResult> Cards(int page, int pageSize, string? status, string? identification);
    Task<ApiResult> CardDetail(int id);
    Task<ApiResult> CreateCard(CardInput body);
    Task<ApiResult> CardLimit(int id, LimitInput body);
    Task<ApiResult> CancelCard(int id);
    Task<ApiResult> Savings(int page, int pageSize, string? status, string? identification, string? type);
    Task<ApiResult> CreateSavings(SavingsInput body);
    Task<ApiResult> AccountTransactions(string accountNumber, int page, int pageSize);
    Task<ApiResult> CancelSavings(string accountNumber);
    Task<ApiResult> Commerces(int page, int pageSize, string? status);
    Task<ApiResult> CommerceDetail(int id);
    Task<ApiResult> CreateCommerce(CommerceInput body);
    Task<ApiResult> EditCommerce(int id, CommerceInput body);
    Task<ApiResult> CommerceStatus(int id, StatusInput body);
    Task<ApiResult> PayTransactions(int commerceId, int page, int pageSize);
    Task<ApiResult> ProcessPayment(int commerceId, PayInput body);
}