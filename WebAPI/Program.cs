using Application.Interfaces;
using Application.Models;
using FluentValidation;
using Infrastructure;
using MediatR;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Persistence;
using Persistence.Identity;
using Serilog;
using System.Security.Claims;
using System.Text;
using WebAPI.Services;

var builder=WebApplication.CreateBuilder(args);
var key=builder.Configuration["Jwt:Key"] ?? throw new InvalidOperationException("Configure Jwt:Key con user-secrets.");
if(Encoding.UTF8.GetByteCount(key)<32)throw new InvalidOperationException("Jwt:Key requiere al menos 32 bytes.");
builder.Host.UseSerilog((context, config) => config
    .MinimumLevel.Information()
    .MinimumLevel.Override("Microsoft", Serilog.Events.LogEventLevel.Warning)
    .MinimumLevel.Override("Microsoft.Hosting.Lifetime", Serilog.Events.LogEventLevel.Information)
    .MinimumLevel.Override("Microsoft.AspNetCore.Diagnostics.ExceptionHandlerMiddleware", Serilog.Events.LogEventLevel.Fatal)
    .MinimumLevel.Override("Microsoft.EntityFrameworkCore.Database.Command", Serilog.Events.LogEventLevel.Fatal)
    .Enrich.FromLogContext()
    .WriteTo.Console(outputTemplate: "[{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} {Level:u3}] {Message:lj} | Usuario={UserId} Rol={Role} Correlacion={CorrelationId} Accion={Endpoint}{NewLine}"));
builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddPersistence(builder.Configuration.GetConnectionString("Bank"));
builder.Services.AddScoped(typeof(IRepository<>),typeof(Repository<>));
builder.Services.AddScoped<IEmail,Email>();
builder.Services.AddScoped<BankService>();
builder.Services.AddScoped<IApiService,ApiService>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddMediatR(cfg=>{cfg.RegisterServicesFromAssemblyContaining<Application.Services.LoginCommandHandler>();cfg.AddOpenBehavior(typeof(ValidationBehavior<,>));});
builder.Services.AddTransient(typeof(IValidator<>),typeof(ApiValidator<>));
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options=>
{
    options.TokenValidationParameters=new TokenValidationParameters {ValidateIssuer=true,ValidIssuer="ArtemisBankingPro",ValidateAudience=true,ValidAudience="ArtemisBankingPro",ValidateLifetime=true,ValidateIssuerSigningKey=true,IssuerSigningKey=new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),ClockSkew=TimeSpan.Zero};
    options.Events=new JwtBearerEvents {OnTokenValidated=async context=>
    {
        var manager=context.HttpContext.RequestServices.GetRequiredService<UserManager<User>>();var db=context.HttpContext.RequestServices.GetRequiredService<BankDb>();var id=context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);var user=id==null?null:await manager.FindByIdAsync(id);
        if(user==null||!user.IsActive){context.Fail("Usuario inactivo.");return;}
        var role=context.Principal?.FindFirstValue(ClaimTypes.Role);if(role==null||!await manager.IsInRoleAsync(user,role)){context.Fail("Rol invalido.");return;}
        if(role=="Comercio"&&(!user.CommerceId.HasValue||context.Principal?.FindFirstValue("commerceId")!=user.CommerceId.Value.ToString()||!await db.Commerces.AnyAsync(x=>x.Id==user.CommerceId&&x.IsActive)))context.Fail("Comercio inactivo.");
    }};
});
builder.Services.AddAuthorization();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options=>
{
    options.SwaggerDoc("v1",new OpenApiInfo{Title="Artemis Banking Pro API",Version="v1"});
    options.AddSecurityDefinition("Bearer",new OpenApiSecurityScheme{Type=SecuritySchemeType.Http,Scheme="bearer",BearerFormat="JWT",Description="Ingrese el JWT obtenido en /account/login"});
    options.AddSecurityRequirement(new OpenApiSecurityRequirement{{new OpenApiSecurityScheme{Reference=new OpenApiReference{Type=ReferenceType.SecurityScheme,Id="Bearer"}},Array.Empty<string>()}});
});
builder.Services.AddAutoMapper(cfg => { cfg.LicenseKey = builder.Configuration["AutoMapper:LicenseKey"]; }, typeof(Application.Models.BankProfile));
var app=builder.Build();
app.UseExceptionHandler();app.UseStatusCodePages();
if(app.Environment.IsDevelopment()){app.UseSwagger();app.UseSwaggerUI();using var scope=app.Services.CreateScope();var db=scope.ServiceProvider.GetRequiredService<BankDb>();await db.Database.MigrateAsync();var password=app.Configuration["Seed:Password"];if(!string.IsNullOrWhiteSpace(password))await Seed.Run(scope.ServiceProvider,password);}
app.UseRouting();
app.UseAuthentication();
app.UseMiddleware<Infrastructure.Audit>();
app.UseAuthorization();app.MapControllers();app.Run();