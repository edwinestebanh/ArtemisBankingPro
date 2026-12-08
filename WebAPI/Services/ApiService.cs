using Application.Models;
using Application.Interfaces;
using Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Persistence;
using Persistence.Identity;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
namespace WebAPI.Services;
public class ApiService(BankDb db, UserManager<User> users, SignInManager<User> signIn, BankService bank, IEmail email, IConfiguration config, IHttpContextAccessor http, ILogger<ApiService> logger)
{
    private ClaimsPrincipal Principal => http.HttpContext!.User;
    private string Actor => users.GetUserId(Principal)!;
    private static ApiResult Ok(object data)=>new(200,data);
    private static ApiResult Created(object data)=>new(201,data);
    private static ApiResult Done()=>new(204);
    private static ApiError Missing(string item)=>new(404,item+" no encontrado.");
    private static void Need(bool condition,string message)=>BankService.Check(condition,message);
    private async Task<User> GetUser(string id)=>await users.FindByIdAsync(id) ?? throw Missing("Usuario");
    private async Task<Commerce> GetCommerce(int id)=>await db.Commerces.FindAsync(id) ?? throw Missing("Comercio");
    private async Task<Account> GetAccount(string number)=>await db.Accounts.SingleOrDefaultAsync(x=>x.Number==number) ?? throw Missing("Cuenta");
    private static Dictionary<string,object> Page<T>(IEnumerable<T> items,int page,int pageSize)
    {
        Need(page>0 && pageSize>=1 && pageSize<=20,"Paginacion invalida.");var list=items.ToList();var skip=(long)(page-1)*pageSize;return new(){["page"]=page,["pageSize"]=pageSize,["totalRecords"]=list.Count,["totalPages"]=(int)Math.Ceiling(list.Count/(double)pageSize),["data"]=skip>int.MaxValue?new List<T>():list.Skip((int)skip).Take(pageSize).ToList()};
    }
    private static bool State(bool active,string? status,string? identification,string yes,string no,string all)
    {
        if(string.IsNullOrWhiteSpace(status)) return !string.IsNullOrWhiteSpace(identification)||active;
        status=status.ToLowerInvariant();Need(status==yes||status==no||status==all,"Estado invalido.");return status==all||active==(status==yes);
    }
    private async Task<Dictionary<string,User>> ClientIds(string? identification)=> (await db.Users.ToListAsync()).Where(x=>string.IsNullOrEmpty(identification)||x.Document==identification).ToDictionary(x=>x.Id);
    private async Task<object> UserView(User u)
    {
        var role=(await users.GetRolesAsync(u)).FirstOrDefault();var account=await db.Accounts.SingleOrDefaultAsync(x=>x.UserId==u.Id&&x.IsMain);var commerce=u.CommerceId.HasValue?await db.Commerces.FindAsync(u.CommerceId.Value):null;
        return new {u.Id,u.UserName,identification=u.Document,u.FirstName,u.LastName,u.Email,role,u.IsActive,u.CommerceId,commerceName=commerce?.Name,mainAccount=account==null?null:new {accountNumber=account.Number,account.Balance,isPrincipal=account.IsMain,status=account.IsActive?"Activa":"Cancelada"}};
    }
    private async Task<List<object>> UserList(bool commerce,string? role)
    {
        var list=new List<object>();foreach(var u in (await db.Users.ToListAsync()).AsEnumerable().Reverse()){var roles=await users.GetRolesAsync(u);if(roles.Contains("Comercio")!=commerce||(!string.IsNullOrEmpty(role)&&!roles.Contains(role)))continue;list.Add(await UserView(u));}return list;
    }
    private async Task UniqueUser(string document,string address,string name,string? id)
    {
        var normalizedEmail=users.NormalizeEmail(address);var normalizedName=users.NormalizeName(name);if(await db.Users.AnyAsync(x=>x.Id!=id&&(x.Document==document||x.NormalizedEmail==normalizedEmail||x.NormalizedUserName==normalizedName)))throw new ApiError(409,"Usuario, correo o cedula ya existe.");
    }
    private async Task<ApiResult> NewUser(UserInput body,string role,int? commerceId)
    {
        Need(body.Password==body.ConfirmPassword,"Las contrasenas deben coincidir.");BankService.Amount(body.InitialAmount);await UniqueUser(body.Identification,body.Email,body.UserName,null);
        await using var tx=await db.Database.BeginTransactionAsync();var u=new User{FirstName=body.FirstName,LastName=body.LastName,Document=body.Identification,Email=body.Email,UserName=body.UserName,CommerceId=commerceId,IsActive=false};BankService.Identity(await users.CreateAsync(u,body.Password));BankService.Identity(await users.AddToRoleAsync(u,role));
        if(role is "Cliente" or "Comercio"){var a=new Account{UserId=u.Id,Number=await bank.Number(),IsMain=true,Balance=body.InitialAmount};db.Accounts.Add(a);if(body.InitialAmount>0)bank.Move(a,body.InitialAmount,"CREDITO","Monto inicial",Actor);}
        var token=bank.Token(u.Id,"Activation",null);await db.SaveChangesAsync();await tx.CommitAsync();await email.Send(u.Email!,"Activacion de cuenta",$"Token de confirmacion: {token}");return Created(await UserView(u));
    }
    private static object LoanView(Loan l,User u)=>new {id=l.Id.ToString(),loanNumber=l.Number,clientId=u.Id,clientFullName=u.FirstName+" "+u.LastName,identification=u.Document,capitalAmount=l.Amount,annualInterestRate=l.Rate,termInMonths=l.Months,monthlyInstallment=l.MonthlyPayment,pendingAmount=l.Debt,status=l.IsActive?"Activo":"Completado",clientPaymentStatus=l.Installments.Any(x=>x.DueDate.Date<DateTime.UtcNow.Date&&x.Paid<x.Amount)?"En mora":"Al dia",l.CreatedAt,amortization=l.Installments.OrderBy(x=>x.Number).Select(x=>new {installmentNumber=x.Number,x.DueDate,installmentAmount=x.Amount,interestAmount=x.Interest,capitalAmount=x.Principal,pendingInstallmentAmount=x.Amount-x.Paid,paymentStatus=x.Paid==x.Amount?"Pagada":x.Paid>0?"Parcial":"Pendiente",isLate=x.DueDate.Date<DateTime.UtcNow.Date&&x.Paid<x.Amount})};
    private static object CardView(Card c,User u)=>new {id=c.Id.ToString(),maskedCardNumber="************"+c.Number[^4..],lastFourDigits=c.Number[^4..],clientId=u.Id,clientFullName=u.FirstName+" "+u.LastName,identification=u.Document,creditLimit=c.Limit,availableCredit=c.Limit-c.Debt,currentDebt=c.Debt,expirationDate=c.Expiration.ToString("MM/yy"),status=c.IsActive?"Activa":"Cancelada",c.CreatedAt,consumptions=c.Consumptions.OrderByDescending(x=>x.Id).Select(x=>new {id=x.Id.ToString(),date=x.CreatedAt,x.Amount,commerceName=x.Description,x.Status})};
    private static object AccountView(Account a,User u)=>new {id=a.Id.ToString(),accountNumber=a.Number,clientId=u.Id,clientFullName=u.FirstName+" "+u.LastName,identification=u.Document,a.Balance,type=a.IsMain?"Principal":"Secundaria",status=a.IsActive?"Activa":"Cancelada",a.CreatedAt};
    private static object CommerceView(Commerce c)=>new {c.Id,c.Name,description=c.Address,c.Email,phoneNumber=c.Phone,c.Rnc,c.IsActive};
    private async Task UniqueCommerce(CommerceInput body,int? id)
    {
        var address=body.Email.ToLowerInvariant();if(await db.Commerces.AnyAsync(x=>x.Id!=id&&(x.Rnc==body.Rnc||x.Email.ToLower()==address)))throw new ApiError(409,"RNC o correo ya registrado.");
    }
    private async Task<Commerce> PayCommerce(int id)
    {
        if(Principal.IsInRole("Comercio")){if(!int.TryParse(Principal.FindFirstValue("commerceId"),out id))throw new ApiError(403,"Comercio no asociado.");}var c=await GetCommerce(id);Need(c.IsActive,"Comercio inactivo.");return c;
    }
    public async Task<ApiResult> Login(LoginInput body)
    {
        var user = await users.FindByNameAsync(body.UserName);
        if (user == null || !(await signIn.CheckPasswordSignInAsync(user, body.Password, true)).Succeeded || !user.IsActive) throw new ApiError(401,"Credenciales invalidas o cuenta inactiva.");
        var roles = await users.GetRolesAsync(user);
        var role = roles.FirstOrDefault(x => x is "Administrador" or "Comercio");
        if (role == null) throw new ApiError(403,"Rol no permitido.");
        if (role == "Comercio" && !await db.Commerces.AnyAsync(x => x.Id == user.CommerceId && x.IsActive)) throw new ApiError(403,"Comercio no disponible.");
        var claims = new List<Claim> { new(ClaimTypes.NameIdentifier,user.Id),new(ClaimTypes.Name,user.UserName!),new(ClaimTypes.Role,role),new(JwtRegisteredClaimNames.Iat,DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(),ClaimValueTypes.Integer64) };
        if (user.CommerceId.HasValue) claims.Add(new Claim("commerceId",user.CommerceId.Value.ToString()));
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(config["Jwt:Key"]!));
        var token = new JwtSecurityToken("ArtemisBankingPro","ArtemisBankingPro",claims,expires:DateTime.UtcNow.AddHours(1),signingCredentials:new SigningCredentials(key,SecurityAlgorithms.HmacSha256));
        return Ok(new { jwt = new JwtSecurityTokenHandler().WriteToken(token) });
    }

    public async Task<ApiResult> Confirm(TokenInput body)
    {
        var token = await bank.FindToken(body.Token,"Activation");
        var user = await GetUser(token.UserId);
        Need(!user.IsActive,"La cuenta ya esta activa.");
        if (user.CommerceId.HasValue) Need(await db.Commerces.AnyAsync(x=>x.Id==user.CommerceId && x.IsActive),"Comercio inactivo.");
        await bank.Activate(body.Token); return Done();
    }

    public async Task<ApiResult> GetResetToken(ResetRequest body)
    {
        var user = await users.FindByNameAsync(body.UserName);
        Need(user != null && !string.IsNullOrWhiteSpace(user.Email),"Usuario o correo no encontrado.");
        Need(await users.IsInRoleAsync(user!,"Administrador") || await users.IsInRoleAsync(user!,"Comercio"),"Rol no permitido.");
        await using var tx = await db.Database.BeginTransactionAsync();
        var old = await db.AccountTokens.Where(x=>x.UserId==user!.Id && x.Purpose=="Reset" && !x.Used).ToListAsync();
        foreach(var t in old) t.Used=true;
        user!.IsActive=false; BankService.Identity(await users.UpdateAsync(user)); BankService.Identity(await users.UpdateSecurityStampAsync(user));
        var token=bank.Token(user.Id,"Reset",DateTime.UtcNow.AddMinutes(30));
        await db.SaveChangesAsync(); await tx.CommitAsync();
        if (!await email.Send(user.Email!,"Token de restablecimiento",$"Token: {token}. Vigencia: 30 minutos.")) throw new ApiError(503,"No fue posible enviar el correo. Configure SMTP.");
        return Done();
    }

    public async Task<ApiResult> ResetPassword(ResetInput body)
    {
        var token=await bank.FindToken(body.Token,"Reset"); Need(token.UserId==body.UserId,"Token no valido para el usuario.");
        var user=await GetUser(body.UserId);
        if(user.CommerceId.HasValue) Need(await db.Commerces.AnyAsync(x=>x.Id==user.CommerceId && x.IsActive),"Comercio inactivo.");
        await bank.Reset(body.Token,body.Password,body.ConfirmPassword); return Done();
    }

    public async Task<ApiResult> Users(int page, int pageSize, string? role)
    {
        var list=await UserList(false,role); return Ok(Page(list,page,pageSize));
    }

    public async Task<ApiResult> CommerceUsers(int page, int pageSize)
    {
        return Ok(Page(await UserList(true,null),page,pageSize));
    }

    public async Task<ApiResult> UserDetail(string id)
    {
        return Ok(await UserView(await GetUser(id)));
    }

    public async Task<ApiResult> CreateUser(UserInput body)
    {
        Need(body.Role is "Administrador" or "Cajero" or "Cliente","Rol invalido."); return await NewUser(body,body.Role!,null);
    }

    public async Task<ApiResult> CreateCommerceUser(int commerceId, UserInput body)
    {
        var commerce=await GetCommerce(commerceId); Need(commerce.IsActive,"Comercio inactivo.");
        if(await db.Users.AnyAsync(x=>x.CommerceId==commerceId)) throw new ApiError(409,"El comercio ya tiene un usuario.");
        return await NewUser(body,"Comercio",commerceId);
    }

    public async Task<ApiResult> EditUser(string id, EditInput body)
    {
        var user=await GetUser(id); Need(id!=Actor,"No puede modificar su cuenta.");
        await UniqueUser(body.Identification,body.Email,body.UserName,id); BankService.Amount(body.AdditionalAmount);
        await using var tx=await db.Database.BeginTransactionAsync();
        user.FirstName=body.FirstName; user.LastName=body.LastName; user.Document=body.Identification; user.Email=body.Email; user.UserName=body.UserName;
        BankService.Identity(await users.UpdateAsync(user));
        if(!string.IsNullOrWhiteSpace(body.Password)){Need(body.Password==body.ConfirmPassword,"Las contrasenas deben coincidir."); BankService.Identity(await users.ResetPasswordAsync(user,await users.GeneratePasswordResetTokenAsync(user),body.Password));}
        if(body.AdditionalAmount>0){Need(await users.IsInRoleAsync(user,"Cliente") || await users.IsInRoleAsync(user,"Comercio"),"Monto adicional no permitido."); var main=await bank.Main(id); main.Balance+=body.AdditionalAmount; bank.Move(main,body.AdditionalAmount,"CREDITO","Monto adicional",Actor);}
        await db.SaveChangesAsync();await tx.CommitAsync();return Done();
    }

    public async Task<ApiResult> UserStatus(string id, StatusInput body)
    {
        var user=await GetUser(id); Need(id!=Actor,"No puede cambiar su estado.");
        if(body.IsActive==true && user.CommerceId.HasValue) Need(await db.Commerces.AnyAsync(x=>x.Id==user.CommerceId && x.IsActive),"Comercio inactivo.");
        user.IsActive=body.IsActive!.Value; BankService.Identity(await users.UpdateAsync(user)); BankService.Identity(await users.UpdateSecurityStampAsync(user));return Done();
    }

    public async Task<ApiResult> Loans(int page, int pageSize, string? status, string? identification)
    {
        var ids=await ClientIds(identification); var list=(await db.Loans.Include(x=>x.Installments).ToListAsync()).Where(x=>ids.ContainsKey(x.UserId) && State(x.IsActive,status,identification,"activos","completados","todos")).OrderByDescending(x=>x.IsActive).ThenByDescending(x=>x.Id).Select(x=>LoanView(x,ids[x.UserId]));return Ok(Page(list,page,pageSize));
    }

    public async Task<ApiResult> LoanDetail(int id)
    {
        var loan=await db.Loans.Include(x=>x.Installments).SingleOrDefaultAsync(x=>x.Id==id) ?? throw Missing("Prestamo");return Ok(LoanView(loan,await GetUser(loan.UserId)));
    }

    public async Task<ApiResult> CreateLoan(LoanInput body)
    {
        await GetUser(body.ClientId);if(!await bank.CreateLoan(body.ClientId,body.CapitalAmount,body.AnnualInterestRate,body.TermInMonths,body.ConfirmHighRisk,Actor)) throw new ApiError(409,"Cliente de alto riesgo. Confirme la asignacion.");
        var loan=await db.Loans.Include(x=>x.Installments).SingleAsync(x=>x.UserId==body.ClientId && x.IsActive);var user=await GetUser(body.ClientId);await email.Send(user.Email!,"Prestamo asignado",$"Prestamo {loan.Number}. Monto RD$ {loan.Amount:N2}."); return Created(LoanView(loan,user));
    }

    public async Task<ApiResult> LoanRate(int id, RateInput body)
    {
        if(await db.Loans.FindAsync(id)==null) throw Missing("Prestamo");await bank.Rate(id,body.AnnualInterestRate!.Value,Actor);return Done();
    }

    public async Task<ApiResult> Cards(int page, int pageSize, string? status, string? identification)
    {
        var ids=await ClientIds(identification);var list=(await db.Cards.ToListAsync()).Where(x=>ids.ContainsKey(x.UserId) && State(x.IsActive,status,identification,"activa","cancelada","todas")).OrderByDescending(x=>x.IsActive).ThenByDescending(x=>x.Id).Select(x=>CardView(x,ids[x.UserId]));return Ok(Page(list,page,pageSize));
    }

    public async Task<ApiResult> CardDetail(int id)
    {
        var card=await db.Cards.Include(x=>x.Consumptions).SingleOrDefaultAsync(x=>x.Id==id) ?? throw Missing("Tarjeta");return Ok(CardView(card,await GetUser(card.UserId)));
    }

    public async Task<ApiResult> CreateCard(CardInput body)
    {
        var user=await GetUser(body.ClientId);await bank.CreateCard(body.ClientId,body.CreditLimit,Actor);var card=await db.Cards.Where(x=>x.UserId==body.ClientId).OrderByDescending(x=>x.Id).FirstAsync();return Created(CardView(card,user));
    }

    public async Task<ApiResult> CardLimit(int id, LimitInput body)
    {
        if(await db.Cards.FindAsync(id)==null) throw Missing("Tarjeta");await bank.Limit(id,body.CreditLimit);return Done();
    }

    public async Task<ApiResult> CancelCard(int id)
    {
        if(await db.Cards.FindAsync(id)==null) throw Missing("Tarjeta");await bank.CancelCard(id,Actor);return Done();
    }

    public async Task<ApiResult> Savings(int page, int pageSize, string? status, string? identification, string? type)
    {
        var ids=await ClientIds(identification);Need(type==null || new[]{"principal","secundaria","todas","todos"}.Contains(type.ToLowerInvariant()),"Tipo invalido.");var list=(await db.Accounts.ToListAsync()).Where(x=>ids.ContainsKey(x.UserId) && State(x.IsActive,status,identification,"activa","cancelada","todas") && (type==null || type.ToLowerInvariant() is "todas" or "todos" || x.IsMain==(type.ToLowerInvariant()=="principal"))).OrderByDescending(x=>x.IsActive).ThenByDescending(x=>x.Id).Select(x=>AccountView(x,ids[x.UserId]));return Ok(Page(list,page,pageSize));
    }

    public async Task<ApiResult> CreateSavings(SavingsInput body)
    {
        var user=await GetUser(body.ClientId);await bank.CreateAccount(body.ClientId,body.InitialBalance,Actor);var account=await db.Accounts.Where(x=>x.UserId==body.ClientId && !x.IsMain).OrderByDescending(x=>x.Id).FirstAsync();return Created(AccountView(account,user));
    }

    public async Task<ApiResult> AccountTransactions(string accountNumber, int page, int pageSize)
    {
        var account=await GetAccount(accountNumber);var list=await db.Movements.Where(x=>x.AccountId==account.Id).OrderByDescending(x=>x.Id).ToListAsync();return Ok(Page(list.Select(x=>new {id=x.Id.ToString(),date=x.CreatedAt,amount=x.Amount,transactionType=x.Type,status=x.Status,origin=x.Description,beneficiary=account.Number}),page,pageSize));
    }

    public async Task<ApiResult> CancelSavings(string accountNumber)
    {
        var account=await GetAccount(accountNumber);await bank.CancelAccount(account.Id,Actor);return Done();
    }

    public async Task<ApiResult> Commerces(int page, int pageSize, string? status)
    {
        var list=(await db.Commerces.OrderByDescending(x=>x.Id).ToListAsync()).Where(x=>status==null || State(x.IsActive,status,null,"activos","inactivos","todos")).Select(CommerceView);return Ok(Page(list,page,pageSize));
    }

    public async Task<ApiResult> CommerceDetail(int id)
    {
        var c=await GetCommerce(id);var u=await db.Users.SingleOrDefaultAsync(x=>x.CommerceId==id);return Ok(new {c.Id,c.Name,description=c.Address,c.Email,phoneNumber=c.Phone,c.Rnc,c.IsActive,associatedUser=u==null?null:new {u.Id,u.UserName,u.Email,u.IsActive}});
    }

    public async Task<ApiResult> CreateCommerce(CommerceInput body)
    {
        await UniqueCommerce(body,null);var c=new Commerce {Name=body.Name,Address=body.Description??"",Email=body.Email,Phone=body.PhoneNumber,Rnc=body.Rnc};db.Commerces.Add(c);await db.SaveChangesAsync();return Created(CommerceView(c));
    }

    public async Task<ApiResult> EditCommerce(int id, CommerceInput body)
    {
        var c=await GetCommerce(id);await UniqueCommerce(body,id);c.Name=body.Name;c.Address=body.Description??"";c.Email=body.Email;c.Phone=body.PhoneNumber;c.Rnc=body.Rnc;await db.SaveChangesAsync();return Done();
    }

    public async Task<ApiResult> CommerceStatus(int id, StatusInput body)
    {
        await using var tx=await db.Database.BeginTransactionAsync();var c=await GetCommerce(id);c.IsActive=body.IsActive!.Value;
        if(!c.IsActive){foreach(var user in await db.Users.Where(x=>x.CommerceId==id).ToListAsync()){user.IsActive=false;BankService.Identity(await users.UpdateAsync(user));BankService.Identity(await users.UpdateSecurityStampAsync(user));}}
        await db.SaveChangesAsync();await tx.CommitAsync();return Done();
    }

    public async Task<ApiResult> PayTransactions(int commerceId, int page, int pageSize)
    {
        var c=await PayCommerce(commerceId);var list=await db.Consumptions.Include(x=>x.Card).Where(x=>x.CommerceId==c.Id && x.Status=="Aprobado").OrderByDescending(x=>x.Id).ToListAsync();var result=Page(list.Select(x=>new {id=x.Id.ToString(),transactionDate=x.CreatedAt,x.Amount,cardLastFourDigits=x.Card.Number[^4..],status=x.Status}),page,pageSize);result["commerceId"]=c.Id;result["commerceName"]=c.Name;return Ok(result);
    }

    public async Task<ApiResult> ProcessPayment(int commerceId, PayInput body)
    {
        BankService.Amount(body.TransactionAmount);Need(body.TransactionAmount>0,"Monto invalido.");
        await using var tx=await db.Database.BeginTransactionAsync();var c=await PayCommerce(commerceId);var merchant=await db.Users.SingleOrDefaultAsync(x=>x.CommerceId==c.Id);Need(merchant!=null && merchant.IsActive,"Comercio sin usuario activo.");var main=await bank.Main(merchant!.Id);
        var card=await db.Cards.SingleOrDefaultAsync(x=>x.Number==body.CardNumber);Need(card!=null && card.IsActive,"Tarjeta invalida.");
        Need(card!.Expiration.Date.AddDays(1-card.Expiration.Day).AddMonths(1)>DateTime.UtcNow.Date && card.Expiration.ToString("MM")==body.MonthExpirationCard && card.Expiration.ToString("yyyy")==body.YearExpirationCard && CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(card.CvcHash),Encoding.UTF8.GetBytes(BankService.Hash(body.Cvc))),"Datos de tarjeta invalidos.");
        var approved=body.TransactionAmount<=card.Limit-card.Debt;db.Consumptions.Add(new Consumption {CardId=card.Id,CommerceId=c.Id,Amount=body.TransactionAmount,Status=approved?"Aprobado":"Rechazado",Description=c.Name});
        if(approved){card.Debt+=body.TransactionAmount;main.Balance+=body.TransactionAmount;db.Movements.Add(new Movement{AccountId=main.Id,Type="CREDITO",Operation="Hermes Pay",Amount=body.TransactionAmount,Description="Tarjeta "+card.Number[^4..],UserId=Actor});}
        await db.SaveChangesAsync();await tx.CommitAsync();logger.LogInformation("Hermes Pay {Approved} por {Actor}, comercio {Commerce}",approved,Actor,c.Id);
        Need(approved,"Credito disponible insuficiente.");var owner=await GetUser(card.UserId);var message=$"Tarjeta terminada en {card.Number[^4..]}. Comercio {c.Name}. Monto RD$ {body.TransactionAmount:N2}. Fecha {DateTime.UtcNow:yyyy-MM-dd HH:mm} UTC.";await email.Send(owner.Email!,"Consumo de tarjeta",message);await email.Send(c.Email,"Pago recibido",message);return Done();
    }
}