using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Persistence.Identity;

namespace Persistence;

public static class Registration
{
    public static IServiceCollection AddPersistence(this IServiceCollection services, string? connection = null)
    {
        services.AddDbContext<BankDb>(options => options.UseSqlite(connection ?? Database.Connection()));
        services.AddIdentityCore<User>(options =>
        {
            options.User.RequireUniqueEmail = true;
            options.Lockout.MaxFailedAccessAttempts = 5;
        }).AddRoles<IdentityRole>().AddEntityFrameworkStores<BankDb>().AddSignInManager().AddDefaultTokenProviders();
        return services;
    }
}