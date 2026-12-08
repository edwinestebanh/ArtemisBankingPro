using Domain.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Persistence.Identity;

namespace Persistence;

public class BankDb : IdentityDbContext<User>
{
    public BankDb(DbContextOptions<BankDb> options) : base(options) { }
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<Movement> Movements => Set<Movement>();
    public DbSet<Loan> Loans => Set<Loan>();
    public DbSet<Installment> Installments => Set<Installment>();
    public DbSet<Card> Cards => Set<Card>();
    public DbSet<Consumption> Consumptions => Set<Consumption>();
    public DbSet<Beneficiary> Beneficiaries => Set<Beneficiary>();
    public DbSet<Commerce> Commerces => Set<Commerce>();
    public DbSet<AccountToken> AccountTokens => Set<AccountToken>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.Entity<User>().HasIndex(x => x.Document).IsUnique();
        builder.Entity<User>().HasIndex(x => x.NormalizedEmail).IsUnique();
        builder.Entity<User>().HasIndex(x => x.CommerceId).IsUnique();
        builder.Entity<User>().HasOne<Commerce>().WithMany().HasForeignKey(x => x.CommerceId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Account>().HasIndex(x => x.Number).IsUnique();
        builder.Entity<Account>().HasIndex(x => x.UserId).IsUnique().HasFilter("IsMain = 1");
        builder.Entity<Loan>().HasIndex(x => x.Number).IsUnique();
        builder.Entity<Card>().HasIndex(x => x.Number).IsUnique();
        builder.Entity<Commerce>().HasIndex(x => x.Rnc).IsUnique();
        builder.Entity<Commerce>().HasIndex(x => x.Email).IsUnique();
        builder.Entity<Beneficiary>().HasIndex(x => new { x.UserId, x.AccountId }).IsUnique();
        builder.Entity<Installment>().HasIndex(x => new { x.LoanId, x.Number }).IsUnique();
        builder.Entity<AccountToken>().HasIndex(x => x.Hash).IsUnique();
        builder.Entity<Account>().HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Loan>().HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Card>().HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Beneficiary>().HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<AccountToken>().HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Movement>().HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Consumption>().HasOne<Commerce>().WithMany().HasForeignKey(x => x.CommerceId).OnDelete(DeleteBehavior.Restrict);
        foreach (var entity in builder.Model.GetEntityTypes())
        {
            foreach (var property in entity.GetProperties().Where(x => x.ClrType == typeof(decimal)))
            {
                property.SetPrecision(18);
                property.SetScale(2);
            }
        }
        builder.Entity<Loan>().Property(x => x.Rate).HasPrecision(9, 4);
    }
}