using Application.Interfaces;
using Application.Models;
using Domain.Entities;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Persistence;
using Persistence.Identity;
using Xunit;

namespace IntegrationTests;

public class BankTests : IDisposable
{
    private readonly SqliteConnection connection;
    private readonly BankDb db;
    private readonly OperationService operations;
    private readonly Account source;
    private readonly Account target;

    public BankTests()
    {
        connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        db = new BankDb(new DbContextOptionsBuilder<BankDb>().UseSqlite(connection).Options);
        db.Database.EnsureCreated();
        db.Users.AddRange(new User { Id = "a", UserName = "a", Document = "100", IsActive = true }, new User { Id = "b", UserName = "b", Document = "200", IsActive = true }, new User { Id = "cashier", UserName = "cashier", Document = "300", IsActive = true });
        db.SaveChanges();
        source = new Account { UserId = "a", Number = "100000001", IsMain = true, Balance = 1000m };
        target = new Account { UserId = "b", Number = "100000002", IsMain = true, Balance = 100m };
        db.Accounts.AddRange(source, target);
        db.SaveChanges();
        operations = new OperationService(db, new TestEmail(), NullLogger<OperationService>.Instance);
    }

    [Fact]
    public async Task DepositUpdatesBalanceAndHistory()
    {
        await operations.Execute(new Operation { Kind = "Deposito", Target = source.Number, Amount = 500m }, "cashier", true);
        db.ChangeTracker.Clear();
        Assert.Equal(1500m, (await db.Accounts.FindAsync(source.Id))!.Balance);
        var movement = await db.Movements.SingleAsync();
        Assert.Equal("CREDITO", movement.Type);
        Assert.Equal("cashier", movement.UserId);
        Assert.Equal(500m, movement.Amount);
    }

    [Fact]
    public async Task WithdrawalUpdatesBalance()
    {
        await operations.Execute(new Operation { Kind = "Retiro", Source = source.Number, Amount = 100m }, "cashier", true);
        Assert.Equal(900m, source.Balance);
        Assert.Equal("DEBITO", (await db.Movements.SingleAsync()).Type);
    }

    [Fact]
    public async Task TransferCreatesTwoMovements()
    {
        await operations.Execute(new Operation { Kind = "Express", Source = source.Number, Target = target.Number, Amount = 250m }, "a", false);
        db.ChangeTracker.Clear();
        Assert.Equal(750m, (await db.Accounts.FindAsync(source.Id))!.Balance);
        Assert.Equal(350m, (await db.Accounts.FindAsync(target.Id))!.Balance);
        var movements = await db.Movements.ToListAsync();
        Assert.Equal(2, movements.Count);
        Assert.Single(movements.Select(x => x.Reference).Distinct());
        Assert.Contains(movements, x => x.Type == "DEBITO");
        Assert.Contains(movements, x => x.Type == "CREDITO");
    }

    [Fact]
    public async Task InsufficientFundsPreservesBalances()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(() => operations.Execute(new Operation { Kind = "Express", Source = source.Number, Target = target.Number, Amount = 2000m }, "a", false));
        db.ChangeTracker.Clear();
        Assert.Equal(1000m, (await db.Accounts.FindAsync(source.Id))!.Balance);
        Assert.Equal(100m, (await db.Accounts.FindAsync(target.Id))!.Balance);
        Assert.Equal("Rechazada", (await db.Movements.SingleAsync()).Status);
    }

    [Fact]
    public async Task ClientCannotUseOtherAccount()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(() => operations.Execute(new Operation { Kind = "Express", Source = target.Number, Target = source.Number, Amount = 10m }, "a", false));
        Assert.Empty(await db.Movements.ToListAsync());
    }

    [Fact]
    public async Task BeneficiaryCanBeAddedAndRemoved()
    {
        await operations.AddBeneficiary("a", target.Number);
        var item = await db.Beneficiaries.SingleAsync();
        Assert.Equal(target.Id, item.AccountId);
        await operations.RemoveBeneficiary("a", item.Id);
        Assert.Empty(await db.Beneficiaries.ToListAsync());
        Assert.Equal(2, await db.Accounts.CountAsync());
    }

    [Fact]
    public async Task OwnAccountCannotBeBeneficiary()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(() => operations.AddBeneficiary("a", source.Number));
        Assert.Empty(await db.Beneficiaries.ToListAsync());
    }

    [Fact]
    public async Task AdvanceChargesInterest()
    {
        var card = new Card { UserId = "a", Number = "1234567890123456", CvcHash = "test", Limit = 500m, Expiration = DateTime.UtcNow.AddYears(1) };
        db.Cards.Add(card);
        await db.SaveChangesAsync();
        await operations.Execute(new Operation { Kind = "Avance", Product = card.Id, Target = source.Number, Amount = 100m }, "a", false);
        Assert.Equal(1100m, source.Balance);
        Assert.Equal(106.25m, card.Debt);
        Assert.Equal(106.25m, (await db.Consumptions.SingleAsync()).Amount);
    }

    [Fact]
    public async Task CardPaymentReducesDebt()
    {
        var card = new Card { UserId = "a", Number = "1234567890123456", CvcHash = "test", Limit = 500m, Debt = 200m, Expiration = DateTime.UtcNow.AddYears(1) };
        db.Cards.Add(card);
        await db.SaveChangesAsync();
        await operations.Execute(new Operation { Kind = "Pago tarjeta", Product = card.Id, Source = source.Number, Amount = 50m }, "a", false);
        Assert.Equal(950m, source.Balance);
        Assert.Equal(150m, card.Debt);
    }

    [Fact]
    public async Task LoanPaymentUsesOldestInstallment()
    {
        var loan = new Loan { UserId = "a", Number = "100000003", Amount = 200m, Debt = 200m, Months = 2, MonthlyPayment = 100m, Installments = new List<Installment> { new() { Number = 1, DueDate = DateTime.Today.AddMonths(1), Amount = 100m }, new() { Number = 2, DueDate = DateTime.Today.AddMonths(2), Amount = 100m } } };
        db.Loans.Add(loan);
        await db.SaveChangesAsync();
        await operations.Execute(new Operation { Kind = "Pago prestamo", Product = loan.Id, Source = source.Number, Amount = 150m }, "a", false);
        Assert.Equal(850m, source.Balance);
        Assert.Equal(50m, loan.Debt);
        Assert.Equal(100m, loan.Installments[0].Paid);
        Assert.Equal(50m, loan.Installments[1].Paid);
    }

    [Fact]
    public async Task RepositoryPersistsAccount()
    {
        var repository = new Repository<Account>(db);
        var account = new Account { UserId = "a", Number = "100000009", Balance = 12.34m };
        await repository.Add(account);
        await repository.Save();
        db.ChangeTracker.Clear();
        Assert.Equal(12.34m, (await repository.Get(account.Id))!.Balance);
        Assert.Equal(3, (await repository.List()).Count);
    }

    public void Dispose()
    {
        db.Dispose();
        connection.Dispose();
    }

    private sealed class TestEmail : IEmail
    {
        public Task<bool> Send(string address, string subject, string body) => Task.FromResult(true);
    }
}