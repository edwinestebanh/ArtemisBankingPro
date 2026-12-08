using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Persistence;

public static class Database
{
    public static string Connection()
    {
        var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ArtemisBankingPro");
        Directory.CreateDirectory(folder);
        return $"Data Source={Path.Combine(folder, "bank.db")};Foreign Keys=True";
    }
}

public class BankDbFactory : IDesignTimeDbContextFactory<BankDb>
{
    public BankDb CreateDbContext(string[] args)
    {
        return new BankDb(new DbContextOptionsBuilder<BankDb>().UseSqlite(Database.Connection()).Options);
    }
}