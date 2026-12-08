using Application.Interfaces;
using Application.Models;
using Application.Services;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Persistence;

public class OperationService(BankDb db, IEmail email, ILogger<OperationService> logger)
{
    public static string[] ClientKinds = ["Express", "Beneficiario", "Transferencia", "Pago tarjeta", "Pago prestamo", "Avance"];
    public static string[] CashierKinds = ["Deposito", "Retiro", "Terceros", "Pago tarjeta", "Pago prestamo"];
    public async Task<Account> AccountByNumber(string? number, string? owner = null)
    {
        var account = await db.Accounts.SingleOrDefaultAsync(x => x.Number == number && x.IsActive);
        BankService.Check(account != null && (owner == null || account.UserId == owner), "Cuenta invalida o no disponible.");
        return account!;
    }
    public async Task AddBeneficiary(string actor, string number)
    {
        var account = await AccountByNumber(number);
        BankService.Check(account.UserId != actor, "No puede agregar una cuenta propia.");
        BankService.Check(!await db.Beneficiaries.AnyAsync(x => x.UserId == actor && x.AccountId == account.Id), "El beneficiario ya existe.");
        db.Beneficiaries.Add(new Beneficiary { UserId = actor, AccountId = account.Id });
        await db.SaveChangesAsync();
    }
    public async Task RemoveBeneficiary(string actor, int id)
    {
        var item = await db.Beneficiaries.SingleOrDefaultAsync(x => x.Id == id && x.UserId == actor);
        BankService.Check(item != null, "Beneficiario no encontrado.");
        db.Beneficiaries.Remove(item!);
        await db.SaveChangesAsync();
    }
    public async Task<string> Describe(Operation form, string actor, bool cashier)
    {
        BankService.Check((cashier ? CashierKinds : ClientKinds).Contains(form.Kind), "Operacion no permitida.");
        BankService.Amount(form.Amount);
        BankService.Check(form.Amount > 0, "El monto debe ser mayor que cero.");
        if (form.Kind is "Express" or "Beneficiario" or "Transferencia" or "Terceros" or "Avance" or "Deposito")
        {
            var target = await AccountByNumber(form.Target, form.Kind is "Transferencia" or "Avance" ? actor : null);
            var user = await db.Users.FindAsync(target.UserId);
            return $"Destino: {target.Number} - {user?.FirstName} {user?.LastName}.";
        }
        return $"Cuenta origen: {form.Source}.";
    }
    public async Task<string> Execute(Operation form, string actor, bool cashier)
    {
        BankService.Check((cashier ? CashierKinds : ClientKinds).Contains(form.Kind), "Operacion no permitida.");
        var amount = BankService.Amount(form.Amount);
        BankService.Check(amount > 0, "El monto debe ser mayor que cero.");
        var kind = form.Kind;
        var owner = cashier ? null : actor;
        var reference = Guid.NewGuid().ToString("N");
        var notices = new List<(string Id,string Text)>();
        await using var tx = await db.Database.BeginTransactionAsync();
        void Move(Account account, decimal value, string type, string detail, string status = "Aprobada") => db.Movements.Add(new Movement { Account = account, Type = type, Amount = value, Operation = kind, Description = detail, Status = status, UserId = actor, Reference = reference });
        async Task Reject(Account account, string message)
        {
            Move(account, amount, "DEBITO", message, "Rechazada");
            await db.SaveChangesAsync(); await tx.CommitAsync();
            logger.LogWarning("Operacion {Kind} {Result} por {Actor}, monto {Amount}", kind, "Rechazada", actor, amount);
            throw new InvalidOperationException(message);
        }
        async Task Debit(Account account)
        {
            if (account.Balance < amount) await Reject(account, "Fondos insuficientes.");
            account.Balance -= amount;
        }
        if (kind == "Deposito")
        {
            var target = await AccountByNumber(form.Target);
            target.Balance += amount; Move(target, amount, "CREDITO", "Deposito en caja");
            notices.Add((target.UserId, $"Deposito por RD$ {amount:N2}."));
        }
        else if (kind == "Avance")
        {
            var target = await AccountByNumber(form.Target, actor);
            var card = await db.Cards.SingleOrDefaultAsync(x => x.Id == form.Product && x.UserId == actor && x.IsActive);
            BankService.Check(card != null && card.Expiration.Date.AddDays(1 - card.Expiration.Day).AddMonths(1) > DateTime.UtcNow.Date, "Tarjeta invalida o vencida.");
            var total = amount + LoanMath.Money(amount * 0.0625m);
            var approved = total <= card!.Limit - card.Debt;
            db.Consumptions.Add(new Consumption { CardId = card.Id, Amount = total, Status = approved ? "Aprobado" : "Rechazado", Description = "AVANCE" });
            if (!approved)
            {
                await db.SaveChangesAsync(); await tx.CommitAsync();
                logger.LogWarning("Operacion Avance {Result} por {Actor}, monto {Amount}", "Rechazada", actor, amount);
                throw new InvalidOperationException("Credito disponible insuficiente.");
            }
            card.Debt += total; target.Balance += amount;
            Move(target, amount, "CREDITO", "Avance tarjeta " + card.Number[^4..]);
            notices.Add((actor, $"Avance por RD$ {amount:N2}. Total cargado RD$ {total:N2}."));
        }
        else
        {
            var source = await AccountByNumber(form.Source, owner);
            if (kind == "Retiro")
            {
                await Debit(source); Move(source, amount, "DEBITO", "Retiro en caja");
            }
            else if (kind is "Pago tarjeta" or "Pago prestamo")
            {
                if (kind == "Pago tarjeta")
                {
                    var card = await db.Cards.SingleOrDefaultAsync(x => x.Id == form.Product && x.IsActive && (cashier || x.UserId == actor));
                    BankService.Check(card != null && card.Debt > 0, "Tarjeta sin deuda o no disponible.");
                    BankService.Check(amount <= card!.Debt, "El monto supera la deuda de la tarjeta.");
                    await Debit(source); card.Debt -= amount;
                    Move(source, amount, "DEBITO", "Tarjeta " + card.Number[^4..]);
                    if (card.UserId != source.UserId) notices.Add((card.UserId, $"Pago de tarjeta por RD$ {amount:N2}."));
                }
                else
                {
                    var loan = await db.Loans.Include(x => x.Installments).SingleOrDefaultAsync(x => x.Id == form.Product && x.IsActive && (cashier || x.UserId == actor));
                    BankService.Check(loan != null && loan.Debt > 0, "Prestamo sin deuda o no disponible.");
                    amount = Math.Min(amount, loan!.Installments.Sum(x => x.Amount - x.Paid));
                    BankService.Check(amount > 0, "No hay cuotas pendientes.");
                    await Debit(source);
                    var remaining = amount;
                    foreach (var item in loan.Installments.OrderBy(x => x.DueDate).ThenBy(x => x.Number))
                    {
                        var paid = Math.Min(remaining, item.Amount - item.Paid); item.Paid += paid; remaining -= paid;
                        if (remaining == 0) break;
                    }
                    loan.Debt = loan.Installments.Sum(x => x.Amount - x.Paid);
                    if (loan.Debt == 0) loan.IsActive = false;
                    Move(source, amount, "DEBITO", "Prestamo " + loan.Number);
                    if (loan.UserId != source.UserId) notices.Add((loan.UserId, $"Pago de prestamo por RD$ {amount:N2}."));
                }
            }
            else
            {
                var target = await AccountByNumber(form.Target, kind == "Transferencia" ? actor : null);
                BankService.Check(target.Id != source.Id, "La cuenta destino debe ser distinta a la de origen.");
                if (kind == "Beneficiario") BankService.Check(await db.Beneficiaries.AnyAsync(x => x.UserId == actor && x.AccountId == target.Id), "El beneficiario no pertenece al cliente.");
                await Debit(source); target.Balance += amount;
                Move(source, amount, "DEBITO", "Destino " + target.Number); Move(target, amount, "CREDITO", "Origen " + source.Number);
                if (target.UserId != source.UserId) notices.Add((target.UserId, $"Transferencia recibida por RD$ {amount:N2}."));
            }
            notices.Add((source.UserId, $"{kind} por RD$ {amount:N2}."));
        }
        await db.SaveChangesAsync(); await tx.CommitAsync();
        logger.LogInformation("Operacion {Kind} {Result} por {Actor}, monto {Amount}", kind, "Aprobada", actor, amount);
        var sent = true;
        foreach (var notice in notices)
        {
            var user = await db.Users.FindAsync(notice.Id);
            if (!string.IsNullOrWhiteSpace(user?.Email)) sent &= await email.Send(user.Email, "Artemis Banking Pro", notice.Text + $" Fecha: {DateTime.UtcNow:yyyy-MM-dd HH:mm} UTC.");
        }
        return $"Operacion realizada correctamente. Monto RD$ {amount:N2}." + (sent ? "" : " No fue posible enviar el correo de notificacion.");
    }
}