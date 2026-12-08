using Application.Interfaces;
using Application.Models;
using AutoMapper;
using Domain.Entities;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Persistence;
using Persistence.Identity;
using System.Security.Claims;
using WebAPI.Services;
using Xunit;

namespace IntegrationTests;

public class HermesTests : IDisposable
{
    private readonly SqliteConnection connection;
    private readonly BankDb db;
    private readonly ServiceProvider provider;
    private readonly UserManager<User> users;
    private readonly ApiService api;
    private readonly TestEmail email = new();
    private readonly Commerce commerce;
    private readonly Account account;
    private readonly Card card;

    public HermesTests()
    {
        connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        db = new BankDb(new DbContextOptionsBuilder<BankDb>().UseSqlite(connection).Options);
        db.Database.EnsureCreated();
        commerce = new Commerce { Name = "Tienda Demo", Email = "tienda@example.invalid", Rnc = "101999999" };
        db.Commerces.Add(commerce);
        db.SaveChanges();
        db.Users.AddRange(new User { Id = "owner", UserName = "owner", Document = "100", Email = "cliente@example.invalid", IsActive = true }, new User { Id = "merchant", UserName = "merchant", Document = "200", Email = "merchant@example.invalid", CommerceId = commerce.Id, IsActive = true });
        db.SaveChanges();
        account = new Account { UserId = "merchant", Number = "100000001", IsMain = true, Balance = 100m };
        card = new Card { UserId = "owner", Number = "0000000000004242", CvcHash = BankService.Hash("123"), Limit = 1000m, Debt = 100m, Expiration = new DateTime(DateTime.UtcNow.Year + 2, 12, 31) };
        db.AddRange(account, card);
        db.SaveChanges();
        provider = new ServiceCollection().BuildServiceProvider();
        users = new UserManager<User>(new UserStore<User>(db), Options.Create(new IdentityOptions()), new PasswordHasher<User>(), Array.Empty<IUserValidator<User>>(), Array.Empty<IPasswordValidator<User>>(), new UpperInvariantLookupNormalizer(), new IdentityErrorDescriber(), provider, NullLogger<UserManager<User>>.Instance);
        var bank = new BankService(db, users, email, NullLogger<BankService>.Instance);
        var context = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim(ClaimTypes.NameIdentifier, "merchant"), new Claim(ClaimTypes.Role, "Comercio"), new Claim("commerceId", commerce.Id.ToString()) }, "Test")) };
        var mapper = new MapperConfiguration(c => c.AddProfile<BankProfile>(), NullLoggerFactory.Instance).CreateMapper();
        api = new ApiService(mapper, db, users, null!, bank, email, new ConfigurationBuilder().Build(), new HttpContextAccessor { HttpContext = context }, NullLogger<ApiService>.Instance);
    }

    private PayInput Payment(decimal amount, string cvc = "123") => new(card.Number, "12", card.Expiration.Year.ToString(), cvc, amount);

    private async Task CheckBalances(decimal debt, decimal balance)
    {
        db.ChangeTracker.Clear();
        Assert.Equal(debt, (await db.Cards.FindAsync(card.Id))!.Debt);
        Assert.Equal(balance, (await db.Accounts.FindAsync(account.Id))!.Balance);
    }

    [Fact]
    public async Task ApprovedPaymentCreditsCommerceAndRecordsConsumption()
    {
        var result = await api.ProcessPayment(commerce.Id, Payment(250m));
        Assert.Equal(204, result.Status);
        await CheckBalances(350m, 350m);
        var consumption = await db.Consumptions.SingleAsync();
        Assert.Equal("Aprobado", consumption.Status);
        Assert.Equal(250m, consumption.Amount);
        Assert.Equal(commerce.Id, consumption.CommerceId);
        var movement = await db.Movements.SingleAsync();
        Assert.Equal("CREDITO", movement.Type);
        Assert.Equal(250m, movement.Amount);
        Assert.Equal(account.Id, movement.AccountId);
        Assert.Contains("cliente@example.invalid", email.Recipients);
        Assert.Contains(commerce.Email, email.Recipients);
    }

    [Fact]
    public async Task InsufficientCreditRecordsRejectionWithoutChangingMoney()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(() => api.ProcessPayment(commerce.Id, Payment(901m)));
        await CheckBalances(100m, 100m);
        Assert.Equal("Rechazado", (await db.Consumptions.SingleAsync()).Status);
        Assert.Empty(await db.Movements.ToListAsync());
        Assert.Empty(email.Recipients);
    }

    [Fact]
    public async Task InvalidCvcDoesNotMoveMoney()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(() => api.ProcessPayment(commerce.Id, Payment(250m, "999")));
        await CheckBalances(100m, 100m);
        Assert.Empty(await db.Movements.ToListAsync());
        Assert.Empty(await db.Consumptions.ToListAsync());
    }

    [Fact]
    public async Task InactiveCommerceDoesNotReceivePayment()
    {
        commerce.IsActive = false;
        await db.SaveChangesAsync();
        await Assert.ThrowsAsync<InvalidOperationException>(() => api.ProcessPayment(commerce.Id, Payment(250m)));
        await CheckBalances(100m, 100m);
        Assert.Empty(await db.Movements.ToListAsync());
    }

    [Fact]
    public async Task CommerceHistoryUsesCommerceFromClaims()
    {
        await api.ProcessPayment(commerce.Id, Payment(250m));
        var result = await api.PayTransactions(commerce.Id + 999, 1, 20);
        Assert.Equal(200, result.Status);
        var data = Assert.IsType<Dictionary<string, object>>(result.Data);
        Assert.Equal(commerce.Id, Assert.IsType<int>(data["commerceId"]));
        Assert.Equal(1, Assert.IsType<int>(data["totalRecords"]));
    }

    public void Dispose()
    {
        users.Dispose();
        provider.Dispose();
        db.Dispose();
        connection.Dispose();
    }

    private sealed class TestEmail : IEmail
    {
        public List<string> Recipients { get; } = new();
        public Task<bool> Send(string address, string subject, string body)
        {
            Recipients.Add(address);
            return Task.FromResult(true);
        }
    }
}