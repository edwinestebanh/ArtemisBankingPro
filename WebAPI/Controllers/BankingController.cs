using Application.Models;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace WebAPI.Controllers;
[ApiController]
public class BankingController(ISender sender) : ControllerBase
{
    [AllowAnonymous]
    [HttpPost("/account/login")]
    [ProducesResponseType(200)]
    [ProducesResponseType(typeof(ProblemDetails),400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> Login([FromBody] LoginInput body)
    {
        var result=await sender.Send(new LoginCommand(body));
        return result.Status==204?NoContent():StatusCode(result.Status,result.Data);
    }
    [AllowAnonymous]
    [HttpPost("/account/confirm")]
    [ProducesResponseType(204)]
    [ProducesResponseType(typeof(ProblemDetails),400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> Confirm([FromBody] TokenInput body)
    {
        var result=await sender.Send(new ConfirmCommand(body));
        return result.Status==204?NoContent():StatusCode(result.Status,result.Data);
    }
    [AllowAnonymous]
    [HttpPost("/account/get-reset-token")]
    [ProducesResponseType(204)]
    [ProducesResponseType(typeof(ProblemDetails),400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> GetResetToken([FromBody] ResetRequest body)
    {
        var result=await sender.Send(new GetResetTokenCommand(body));
        return result.Status==204?NoContent():StatusCode(result.Status,result.Data);
    }
    [AllowAnonymous]
    [HttpPost("/account/reset-password")]
    [ProducesResponseType(204)]
    [ProducesResponseType(typeof(ProblemDetails),400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> ResetPassword([FromBody] ResetInput body)
    {
        var result=await sender.Send(new ResetPasswordCommand(body));
        return result.Status==204?NoContent():StatusCode(result.Status,result.Data);
    }
    [Authorize(Roles="Administrador")]
    [HttpGet("/api/users")]
    [ProducesResponseType(200)]
    [ProducesResponseType(typeof(ProblemDetails),400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> Users([FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] string? role = null)
    {
        var result=await sender.Send(new UsersQuery(page, pageSize, role));
        return result.Status==204?NoContent():StatusCode(result.Status,result.Data);
    }
    [Authorize(Roles="Administrador")]
    [HttpGet("/api/users/commerce")]
    [ProducesResponseType(200)]
    [ProducesResponseType(typeof(ProblemDetails),400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> CommerceUsers([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var result=await sender.Send(new CommerceUsersQuery(page, pageSize));
        return result.Status==204?NoContent():StatusCode(result.Status,result.Data);
    }
    [Authorize(Roles="Administrador")]
    [HttpGet("/api/users/{id}")]
    [ProducesResponseType(200)]
    [ProducesResponseType(typeof(ProblemDetails),400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> UserDetail([FromRoute] string id)
    {
        var result=await sender.Send(new UserDetailQuery(id));
        return result.Status==204?NoContent():StatusCode(result.Status,result.Data);
    }
    [Authorize(Roles="Administrador")]
    [HttpPost("/api/users")]
    [ProducesResponseType(201)]
    [ProducesResponseType(typeof(ProblemDetails),400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> CreateUser([FromBody] UserInput body)
    {
        var result=await sender.Send(new CreateUserCommand(body));
        return result.Status==204?NoContent():StatusCode(result.Status,result.Data);
    }
    [Authorize(Roles="Administrador")]
    [HttpPost("/api/users/commerce/{commerceId}")]
    [ProducesResponseType(201)]
    [ProducesResponseType(typeof(ProblemDetails),400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> CreateCommerceUser([FromRoute] int commerceId, [FromBody] UserInput body)
    {
        var result=await sender.Send(new CreateCommerceUserCommand(commerceId, body));
        return result.Status==204?NoContent():StatusCode(result.Status,result.Data);
    }
    [Authorize(Roles="Administrador")]
    [HttpPut("/api/users/{id}")]
    [ProducesResponseType(204)]
    [ProducesResponseType(typeof(ProblemDetails),400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> EditUser([FromRoute] string id, [FromBody] EditInput body)
    {
        var result=await sender.Send(new EditUserCommand(id, body));
        return result.Status==204?NoContent():StatusCode(result.Status,result.Data);
    }
    [Authorize(Roles="Administrador")]
    [HttpPatch("/api/users/{id}/status")]
    [ProducesResponseType(204)]
    [ProducesResponseType(typeof(ProblemDetails),400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> UserStatus([FromRoute] string id, [FromBody] StatusInput body)
    {
        var result=await sender.Send(new UserStatusCommand(id, body));
        return result.Status==204?NoContent():StatusCode(result.Status,result.Data);
    }
    [Authorize(Roles="Administrador")]
    [HttpGet("/api/loan")]
    [ProducesResponseType(200)]
    [ProducesResponseType(typeof(ProblemDetails),400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> Loans([FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] string? status = null, [FromQuery] string? identification = null)
    {
        var result=await sender.Send(new LoansQuery(page, pageSize, status, identification));
        return result.Status==204?NoContent():StatusCode(result.Status,result.Data);
    }
    [Authorize(Roles="Administrador")]
    [HttpGet("/api/loan/{id}")]
    [ProducesResponseType(200)]
    [ProducesResponseType(typeof(ProblemDetails),400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> LoanDetail([FromRoute] int id)
    {
        var result=await sender.Send(new LoanDetailQuery(id));
        return result.Status==204?NoContent():StatusCode(result.Status,result.Data);
    }
    [Authorize(Roles="Administrador")]
    [HttpPost("/api/loan")]
    [ProducesResponseType(201)]
    [ProducesResponseType(typeof(ProblemDetails),400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> CreateLoan([FromBody] LoanInput body)
    {
        var result=await sender.Send(new CreateLoanCommand(body));
        return result.Status==204?NoContent():StatusCode(result.Status,result.Data);
    }
    [Authorize(Roles="Administrador")]
    [HttpPatch("/api/loan/{id}/rate")]
    [ProducesResponseType(204)]
    [ProducesResponseType(typeof(ProblemDetails),400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> LoanRate([FromRoute] int id, [FromBody] RateInput body)
    {
        var result=await sender.Send(new LoanRateCommand(id, body));
        return result.Status==204?NoContent():StatusCode(result.Status,result.Data);
    }
    [Authorize(Roles="Administrador")]
    [HttpGet("/api/credit-card")]
    [ProducesResponseType(200)]
    [ProducesResponseType(typeof(ProblemDetails),400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> Cards([FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] string? status = null, [FromQuery] string? identification = null)
    {
        var result=await sender.Send(new CardsQuery(page, pageSize, status, identification));
        return result.Status==204?NoContent():StatusCode(result.Status,result.Data);
    }
    [Authorize(Roles="Administrador")]
    [HttpGet("/api/credit-card/{id}")]
    [ProducesResponseType(200)]
    [ProducesResponseType(typeof(ProblemDetails),400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> CardDetail([FromRoute] int id)
    {
        var result=await sender.Send(new CardDetailQuery(id));
        return result.Status==204?NoContent():StatusCode(result.Status,result.Data);
    }
    [Authorize(Roles="Administrador")]
    [HttpPost("/api/credit-card")]
    [ProducesResponseType(201)]
    [ProducesResponseType(typeof(ProblemDetails),400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> CreateCard([FromBody] CardInput body)
    {
        var result=await sender.Send(new CreateCardCommand(body));
        return result.Status==204?NoContent():StatusCode(result.Status,result.Data);
    }
    [Authorize(Roles="Administrador")]
    [HttpPatch("/api/credit-card/{id}/limit")]
    [ProducesResponseType(204)]
    [ProducesResponseType(typeof(ProblemDetails),400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> CardLimit([FromRoute] int id, [FromBody] LimitInput body)
    {
        var result=await sender.Send(new CardLimitCommand(id, body));
        return result.Status==204?NoContent():StatusCode(result.Status,result.Data);
    }
    [Authorize(Roles="Administrador")]
    [HttpPatch("/api/credit-card/{id}/cancel")]
    [ProducesResponseType(204)]
    [ProducesResponseType(typeof(ProblemDetails),400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> CancelCard([FromRoute] int id)
    {
        var result=await sender.Send(new CancelCardCommand(id));
        return result.Status==204?NoContent():StatusCode(result.Status,result.Data);
    }
    [Authorize(Roles="Administrador")]
    [HttpGet("/api/savings-account")]
    [ProducesResponseType(200)]
    [ProducesResponseType(typeof(ProblemDetails),400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> Savings([FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] string? status = null, [FromQuery] string? identification = null, [FromQuery] string? type = null)
    {
        var result=await sender.Send(new SavingsQuery(page, pageSize, status, identification, type));
        return result.Status==204?NoContent():StatusCode(result.Status,result.Data);
    }
    [Authorize(Roles="Administrador")]
    [HttpPost("/api/savings-account")]
    [ProducesResponseType(201)]
    [ProducesResponseType(typeof(ProblemDetails),400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> CreateSavings([FromBody] SavingsInput body)
    {
        var result=await sender.Send(new CreateSavingsCommand(body));
        return result.Status==204?NoContent():StatusCode(result.Status,result.Data);
    }
    [Authorize(Roles="Administrador")]
    [HttpGet("/api/savings-account/{accountNumber}/transactions")]
    [ProducesResponseType(200)]
    [ProducesResponseType(typeof(ProblemDetails),400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> AccountTransactions([FromRoute] string accountNumber, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var result=await sender.Send(new AccountTransactionsQuery(accountNumber, page, pageSize));
        return result.Status==204?NoContent():StatusCode(result.Status,result.Data);
    }
    [Authorize(Roles="Administrador")]
    [HttpPatch("/api/savings-account/{accountNumber}/cancel")]
    [ProducesResponseType(204)]
    [ProducesResponseType(typeof(ProblemDetails),400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> CancelSavings([FromRoute] string accountNumber)
    {
        var result=await sender.Send(new CancelSavingsCommand(accountNumber));
        return result.Status==204?NoContent():StatusCode(result.Status,result.Data);
    }
    [Authorize(Roles="Administrador")]
    [HttpGet("/api/commerce")]
    [ProducesResponseType(200)]
    [ProducesResponseType(typeof(ProblemDetails),400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> Commerces([FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] string? status = null)
    {
        var result=await sender.Send(new CommercesQuery(page, pageSize, status));
        return result.Status==204?NoContent():StatusCode(result.Status,result.Data);
    }
    [Authorize(Roles="Administrador")]
    [HttpGet("/api/commerce/{id}")]
    [ProducesResponseType(200)]
    [ProducesResponseType(typeof(ProblemDetails),400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> CommerceDetail([FromRoute] int id)
    {
        var result=await sender.Send(new CommerceDetailQuery(id));
        return result.Status==204?NoContent():StatusCode(result.Status,result.Data);
    }
    [Authorize(Roles="Administrador")]
    [HttpPost("/api/commerce")]
    [ProducesResponseType(201)]
    [ProducesResponseType(typeof(ProblemDetails),400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> CreateCommerce([FromBody] CommerceInput body)
    {
        var result=await sender.Send(new CreateCommerceCommand(body));
        return result.Status==204?NoContent():StatusCode(result.Status,result.Data);
    }
    [Authorize(Roles="Administrador")]
    [HttpPut("/api/commerce/{id}")]
    [ProducesResponseType(204)]
    [ProducesResponseType(typeof(ProblemDetails),400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> EditCommerce([FromRoute] int id, [FromBody] CommerceInput body)
    {
        var result=await sender.Send(new EditCommerceCommand(id, body));
        return result.Status==204?NoContent():StatusCode(result.Status,result.Data);
    }
    [Authorize(Roles="Administrador")]
    [HttpPatch("/api/commerce/{id}/status")]
    [ProducesResponseType(204)]
    [ProducesResponseType(typeof(ProblemDetails),400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> CommerceStatus([FromRoute] int id, [FromBody] StatusInput body)
    {
        var result=await sender.Send(new CommerceStatusCommand(id, body));
        return result.Status==204?NoContent():StatusCode(result.Status,result.Data);
    }
    [Authorize(Roles="Administrador,Comercio")]
    [HttpGet("/pay/get-transactions/{commerceId}")]
    [ProducesResponseType(200)]
    [ProducesResponseType(typeof(ProblemDetails),400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> PayTransactions([FromRoute] int commerceId, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var result=await sender.Send(new PayTransactionsQuery(commerceId, page, pageSize));
        return result.Status==204?NoContent():StatusCode(result.Status,result.Data);
    }
    [Authorize(Roles="Administrador,Comercio")]
    [HttpPost("/pay/process-payment/{commerceId}")]
    [ProducesResponseType(204)]
    [ProducesResponseType(typeof(ProblemDetails),400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> ProcessPayment([FromRoute] int commerceId, [FromBody] PayInput body)
    {
        var result=await sender.Send(new ProcessPaymentCommand(commerceId, body));
        return result.Status==204?NoContent():StatusCode(result.Status,result.Data);
    }
}