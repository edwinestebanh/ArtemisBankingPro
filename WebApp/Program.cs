using Application.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Persistence;
using Persistence.Identity;
using Serilog;

var builder = WebApplication.CreateBuilder(args);
builder.Host.UseSerilog((context, config) => config.WriteTo.Console());
builder.Services.AddControllersWithViews(options => options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));
builder.Services.AddProblemDetails();
builder.Services.AddPersistence(builder.Configuration.GetConnectionString("Bank"));
builder.Services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
builder.Services.AddAuthentication(IdentityConstants.ApplicationScheme).AddIdentityCookies();
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/Denied";
    options.Events.OnValidatePrincipal = async context =>
    {
        await SecurityStampValidator.ValidatePrincipalAsync(context);
        var manager = context.HttpContext.RequestServices.GetRequiredService<UserManager<User>>();
        var user = context.Principal == null ? null : await manager.GetUserAsync(context.Principal);
        if (user == null || !user.IsActive) context.RejectPrincipal();
    };
});
builder.Services.AddScoped<Application.Interfaces.IEmail, Infrastructure.Email>();
builder.Services.AddScoped<BankService>();
builder.Services.AddScoped<OperationService>();
builder.Services.AddAutoMapper(cfg => { cfg.LicenseKey = builder.Configuration["AutoMapper:LicenseKey"]; }, typeof(Application.Models.BankProfile), typeof(WebApp.Models.WebProfile));
var app = builder.Build();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllerRoute(name: "default", pattern: "{controller=Account}/{action=Login}/{id?}");
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<BankDb>();
    await db.Database.MigrateAsync();
    var password = app.Configuration["Seed:Password"];
    if (!string.IsNullOrWhiteSpace(password)) await Seed.Run(scope.ServiceProvider, password);
}
app.Run();