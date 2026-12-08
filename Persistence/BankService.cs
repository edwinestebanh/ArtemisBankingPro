using Application.Interfaces;
using Application.Services;
using Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Persistence.Identity;
using System.Security.Cryptography;
using System.Text;

namespace Persistence;

public class BankService(BankDb db, UserManager<User> users, IEmail email, ILogger<BankService> logger)
{
    public static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
    public static void Check(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    public static decimal Amount(decimal value)
    {
        Check(value >= 0 && value <= 1000000000m && value == LoanMath.Money(value), "Monto invalido. Use hasta dos decimales.");
        return value;
    }
    public async Task<string> Number()
    {
        string number;
        do { number = RandomNumberGenerator.GetInt32(100000000, 1000000000).ToString(); }
        while (await db.Accounts.AnyAsync(x => x.Number == number) || await db.Loans.AnyAsync(x => x.Number == number));
        return number;
    }
    public void Move(Account account, decimal amount, string type, string operation, string actor, string? reference = null)
    {
        db.Movements.Add(new Movement { Account = account, Amount = amount, Type = type, Operation = operation, UserId = actor, Reference = reference ?? Guid.NewGuid().ToString("N") });
    }
    public async Task<User> Client(string id)
    {
        var user = await users.FindByIdAsync(id);
        Check(user != null && user.IsActive && await users.IsInRoleAsync(user, "Cliente"), "Seleccione un cliente activo.");
        return user!;
    }
    public async Task<Account> Main(string id)
    {
        var account = await db.Accounts.SingleOrDefaultAsync(x => x.UserId == id && x.IsMain && x.IsActive);
        Check(account != null, "El cliente no tiene una cuenta principal activa.");
        return account!;
    }
    public async Task<decimal> AverageDebt()
    {
        var ids = (await users.GetUsersInRoleAsync("Cliente")).Where(x => x.IsActive).Select(x => x.Id).ToList();
        if (ids.Count == 0) return 0;
        var loans = await db.Loans.Where(x => x.IsActive && ids.Contains(x.UserId)).ToListAsync();
        var cards = await db.Cards.Where(x => x.IsActive && ids.Contains(x.UserId)).ToListAsync();
        return (loans.Sum(x => x.Debt) + cards.Sum(x => x.Debt)) / ids.Count;
    }
    public async Task<bool> CreateUser(string first, string last, string document, string address, string name, string password, string confirm, string role, decimal amount, string actor, string baseUrl)
    {
        Check(new[] { "Administrador", "Cajero", "Cliente" }.Contains(role), "Rol invalido.");
        Check(!string.IsNullOrWhiteSpace(first) && !string.IsNullOrWhiteSpace(last) && !string.IsNullOrWhiteSpace(document) && !string.IsNullOrWhiteSpace(address) && !string.IsNullOrWhiteSpace(name), "Complete todos los campos.");
        Check(!string.IsNullOrWhiteSpace(password) && password == confirm, "Las contrasenas deben coincidir.");
        Check(!await db.Users.AnyAsync(x => x.Document == document), "La cedula ya existe.");
        Amount(amount);
        await using var tx = await db.Database.BeginTransactionAsync();
        var user = new User { FirstName = first, LastName = last, Document = document, Email = address, UserName = name, IsActive = false };
        Identity(await users.CreateAsync(user, password));
        Identity(await users.AddToRoleAsync(user, role));
        if (role == "Cliente")
        {
            var account = new Account { UserId = user.Id, Number = await Number(), IsMain = true, Balance = amount };
            db.Accounts.Add(account);
            if (amount > 0) Move(account, amount, "CREDITO", "Monto inicial", actor);
        }
        var token = Token(user.Id, "Activation", null);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return await email.Send(address, "Activacion de cuenta", $"Active su cuenta: {baseUrl}/Account/Activate?token={token}");
    }
    public static void Identity(IdentityResult result) => Check(result.Succeeded, string.Join("; ", result.Errors.Select(x => x.Description)));
    public string Token(string id, string purpose, DateTime? expires)
    {
        var value = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        db.AccountTokens.Add(new AccountToken { UserId = id, Purpose = purpose, Hash = Hash(value), ExpiresAt = expires });
        return value;
    }
    public async Task<AccountToken> FindToken(string value, string purpose)
    {
        Check(!string.IsNullOrWhiteSpace(value), "El enlace no es valido.");
        var hash = Hash(value);
        var token = await db.AccountTokens.SingleOrDefaultAsync(x => x.Hash == hash && x.Purpose == purpose);
        Check(token != null, "El enlace no es valido.");
        Check(!token!.Used, "Este enlace ya fue utilizado.");
        Check(token.ExpiresAt == null || token.ExpiresAt > DateTime.UtcNow, "El enlace ha expirado.");
        return token;
    }
    public async Task Activate(string value)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        var token = await FindToken(value, "Activation");
        var user = await users.FindByIdAsync(token.UserId) ?? throw new InvalidOperationException("Usuario no encontrado.");
        user.IsActive = true; user.EmailConfirmed = true; token.Used = true;
        Identity(await users.UpdateAsync(user));
        await db.SaveChangesAsync(); await tx.CommitAsync();
    }
    public async Task<bool> RequestReset(string name, string baseUrl)
    {
        var user = await users.FindByNameAsync(name);
        Check(user != null && !await users.IsInRoleAsync(user, "Comercio"), "No existe un usuario registrado con este nombre.");
        Check(!string.IsNullOrWhiteSpace(user!.Email), "El usuario no tiene correo registrado.");
        await using var tx = await db.Database.BeginTransactionAsync();
        var old = await db.AccountTokens.Where(x => x.UserId == user.Id && x.Purpose == "Reset" && !x.Used).ToListAsync();
        foreach (var item in old) item.Used = true;
        user.IsActive = false; Identity(await users.UpdateAsync(user));
        Identity(await users.UpdateSecurityStampAsync(user));
        var value = Token(user.Id, "Reset", DateTime.UtcNow.AddMinutes(30));
        await db.SaveChangesAsync(); await tx.CommitAsync();
        return await email.Send(user.Email!, "Restablecer contrasena", $"Enlace valido por 30 minutos: {baseUrl}/Account/Reset?token={value}");
    }
    public async Task Reset(string value, string password, string confirm)
    {
        Check(!string.IsNullOrWhiteSpace(password) && password == confirm, "Las contrasenas deben coincidir.");
        await using var tx = await db.Database.BeginTransactionAsync();
        var token = await FindToken(value, "Reset");
        var user = await users.FindByIdAsync(token.UserId) ?? throw new InvalidOperationException("Usuario no encontrado.");
        Identity(await users.ResetPasswordAsync(user, await users.GeneratePasswordResetTokenAsync(user), password));
        user.IsActive = true; token.Used = true;
        Identity(await users.UpdateAsync(user)); await db.SaveChangesAsync(); await tx.CommitAsync();
    }
    public async Task EditUser(string id, string first, string last, string document, string address, string name, string? password, string? confirm, decimal amount, string actor)
    {
        Check(id != actor, "No puede modificar su propia cuenta.");
        var user = await users.FindByIdAsync(id) ?? throw new InvalidOperationException("Usuario no encontrado.");
        Check(!await users.IsInRoleAsync(user, "Comercio"), "Usuario no permitido.");
        Check(new[] { first,last,document,address,name }.All(x => !string.IsNullOrWhiteSpace(x)), "Complete todos los campos.");
        Check(!await db.Users.AnyAsync(x => x.Id != id && x.Document == document), "La cedula ya existe.");
        Amount(amount);
        await using var tx = await db.Database.BeginTransactionAsync();
        user.FirstName = first; user.LastName = last; user.Document = document; user.Email = address; user.UserName = name;
        Identity(await users.UpdateAsync(user));
        if (!string.IsNullOrWhiteSpace(password))
        {
            Check(password == confirm, "Las contrasenas deben coincidir.");
            Identity(await users.ResetPasswordAsync(user, await users.GeneratePasswordResetTokenAsync(user), password));
        }
        if (amount > 0)
        {
            Check(await users.IsInRoleAsync(user, "Cliente"), "El monto solo aplica a clientes.");
            var main = await Main(id); main.Balance += amount; Move(main, amount, "CREDITO", "Monto adicional", actor);
        }
        await db.SaveChangesAsync(); await tx.CommitAsync();
    }
    public async Task Status(string id, string actor)
    {
        Check(id != actor, "No puede modificar su propia cuenta.");
        var user = await users.FindByIdAsync(id) ?? throw new InvalidOperationException("Usuario no encontrado.");
        Check(!await users.IsInRoleAsync(user, "Comercio"), "Usuario no permitido.");
        user.IsActive = !user.IsActive;
        Identity(await users.UpdateAsync(user)); Identity(await users.UpdateSecurityStampAsync(user));
    }
    public async Task CreateAccount(string id, decimal amount, string actor)
    {
        Amount(amount);
        await using var tx = await db.Database.BeginTransactionAsync();
        await Client(id); await Main(id);
        var account = new Account { UserId = id, Number = await Number(), Balance = amount };
        db.Accounts.Add(account);
        if (amount > 0) Move(account, amount, "CREDITO", "Balance inicial", actor);
        await db.SaveChangesAsync(); await tx.CommitAsync();
    }
    public async Task CancelAccount(int id, string actor)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        var account = await db.Accounts.FindAsync(id);
        Check(account != null && account.IsActive && !account.IsMain, "Solo se pueden cancelar cuentas secundarias activas.");
        var main = await Main(account!.UserId);
        if (account.Balance > 0)
        {
            var value = account.Balance; var reference = Guid.NewGuid().ToString("N");
            main.Balance += value; account.Balance = 0;
            Move(account, value, "DEBITO", "Cancelacion", actor, reference); Move(main, value, "CREDITO", "Cancelacion", actor, reference);
        }
        account.IsActive = false; await db.SaveChangesAsync(); await tx.CommitAsync();
        logger.LogInformation("Cuenta secundaria cancelada por {Actor}", actor);
    }
    public async Task<bool> CreateLoan(string id, decimal amount, decimal rate, int months, bool confirm, string actor)
    {
        Amount(amount); Check(amount > 0 && rate >= 0 && rate <= 1000 && months >= 6 && months <= 60 && months % 6 == 0, "Monto, plazo o tasa invalido.");
        await using var tx = await db.Database.BeginTransactionAsync();
        await Client(id); var main = await Main(id);
        Check(!await db.Loans.AnyAsync(x => x.UserId == id && x.IsActive), "El cliente ya tiene un prestamo activo.");
        var schedule = LoanMath.Schedule(amount, rate, months, DateTime.UtcNow.Date);
        var debt = (await db.Cards.Where(x => x.UserId == id && x.IsActive).ToListAsync()).Sum(x => x.Debt);
        var total = schedule.Sum(x => x.Amount);
        if (debt + total > await AverageDebt() && !confirm) return false;
        var loan = new Loan { UserId = id, Number = await Number(), Amount = amount, Rate = rate, Months = months, Debt = total, MonthlyPayment = schedule[0].Amount, Installments = schedule };
        db.Loans.Add(loan); main.Balance += amount; Move(main, amount, "CREDITO", "Desembolso de prestamo", actor);
        await db.SaveChangesAsync(); await tx.CommitAsync(); logger.LogInformation("Prestamo creado por {Actor}, monto {Amount}, resultado {Result}", actor, amount, "Aprobado"); return true;
    }
    public async Task<bool> Rate(int id, decimal rate, string actor)
    {
        Check(rate >= 0 && rate <= 1000, "Tasa invalida.");
        await using var tx = await db.Database.BeginTransactionAsync();
        var loan = await db.Loans.Include(x => x.Installments).SingleOrDefaultAsync(x => x.Id == id);
        Check(loan != null && loan.IsActive, "Prestamo no activo.");
        var future = loan!.Installments.Where(x => x.Paid == 0 && x.DueDate.Date > DateTime.UtcNow.Date).OrderBy(x => x.Number).ToList();
        Check(future.Count > 0, "No existen cuotas futuras pendientes para recalcular.");
        var replacement = LoanMath.Schedule(future.Sum(x => x.Principal), rate, future.Count, future[0].DueDate.AddMonths(-1));
        for (int i = 0; i < future.Count; i++) { future[i].Principal = replacement[i].Principal; future[i].Interest = replacement[i].Interest; future[i].Amount = replacement[i].Amount; future[i].RemainingPrincipal = replacement[i].RemainingPrincipal; }
        loan.Rate = rate; loan.MonthlyPayment = replacement[0].Amount; loan.Debt = loan.Installments.Sum(x => x.Amount - x.Paid);
        await db.SaveChangesAsync(); await tx.CommitAsync();
        var user = await users.FindByIdAsync(loan.UserId);
        return await email.Send(user!.Email!, "Actualizacion de tasa", $"Prestamo {loan.Number}. Tasa: {rate}%. Proxima cuota: {loan.MonthlyPayment:N2}.");
    }
    public async Task<bool> CreateCard(string id, decimal limit, string actor)
    {
        Amount(limit); Check(limit > 0, "El limite debe ser mayor que cero.");
        var user = await Client(id);
        string number;
        do { number = string.Concat(Enumerable.Range(0, 16).Select(_ => RandomNumberGenerator.GetInt32(10).ToString())); } while (await db.Cards.AnyAsync(x => x.Number == number));
        var card = new Card { UserId = id, Number = number, Limit = limit, Expiration = DateTime.UtcNow.AddYears(3), CvcHash = Hash(RandomNumberGenerator.GetInt32(1000).ToString("D3")) };
        db.Cards.Add(card); await db.SaveChangesAsync(); logger.LogInformation("Tarjeta asignada por {Actor}, limite {Limit}, tarjeta terminada en {LastFour}", actor, limit, number[^4..]);
        return await email.Send(user.Email!, "Nueva tarjeta", $"Tarjeta terminada en {number[^4..]}. Limite: {limit:N2}. Expiracion: {card.Expiration:MM/yy}.");
    }
    public async Task<bool> Limit(int id, decimal limit)
    {
        Amount(limit); var card = await db.Cards.FindAsync(id);
        Check(card != null && card.IsActive && limit > 0 && limit >= card.Debt, "El limite no puede ser menor que la deuda.");
        card!.Limit = limit; await db.SaveChangesAsync();
        logger.LogInformation("Limite de tarjeta actualizado a {Limit}, tarjeta terminada en {LastFour}", limit, card.Number[^4..]);
        var user = await users.FindByIdAsync(card.UserId);
        return await email.Send(user!.Email!, "Limite actualizado", $"Tarjeta terminada en {card.Number[^4..]}. Nuevo limite: {limit:N2}.");
    }
    public async Task CancelCard(int id, string actor)
    {
        var card = await db.Cards.FindAsync(id);
        Check(card != null && card.IsActive && card.Debt == 0, "Solo se pueden cancelar tarjetas activas sin deuda.");
        card!.IsActive = false; await db.SaveChangesAsync(); logger.LogInformation("Tarjeta cancelada por {Actor}", actor);
    }
}