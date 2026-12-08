using Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Persistence.Identity;

namespace Persistence;

public static class Seed
{
    public static async Task Run(IServiceProvider services, string password)
    {
        var roles = services.GetRequiredService<RoleManager<IdentityRole>>();
        var users = services.GetRequiredService<UserManager<User>>();
        var db = services.GetRequiredService<BankDb>();
        foreach (var role in new[] { "Administrador", "Cajero", "Cliente", "Comercio" })
        {
            if (!await roles.RoleExistsAsync(role))
            {
                var result = await roles.CreateAsync(new IdentityRole(role));
                if (!result.Succeeded) throw new InvalidOperationException(string.Join(", ", result.Errors.Select(x => x.Description)));
            }
        }
        foreach (var item in new[] { ("admin", "Administrador", "00000000001"), ("cajero", "Cajero", "00000000002"), ("cliente", "Cliente", "00000000003") })
        {
            var user = await users.FindByNameAsync(item.Item1);
            if (user == null)
            {
                user = new User { UserName = item.Item1, Email = item.Item1 + "@example.invalid", FirstName = item.Item2, LastName = "Demo", Document = item.Item3, IsActive = true, EmailConfirmed = true };
                var result = await users.CreateAsync(user, password);
                if (!result.Succeeded) throw new InvalidOperationException(string.Join(", ", result.Errors.Select(x => x.Description)));
            }
            if (!await users.IsInRoleAsync(user, item.Item2))
            {
                var result = await users.AddToRoleAsync(user, item.Item2);
                if (!result.Succeeded) throw new InvalidOperationException(string.Join(", ", result.Errors.Select(x => x.Description)));
            }
            if (item.Item2 == "Cliente" && !await db.Accounts.AnyAsync(x => x.UserId == user.Id && x.IsMain))
            {
                db.Accounts.Add(new Account { UserId = user.Id, Number = "100000001", IsMain = true });
                await db.SaveChangesAsync();
            }
        }
    }
}