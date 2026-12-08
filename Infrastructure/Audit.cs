using System.Diagnostics;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Logging;

namespace Infrastructure;

public class Audit(RequestDelegate next, ILogger<Audit> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var timer = Stopwatch.StartNew();
        var authenticated = context.User.Identity?.IsAuthenticated == true;
        var rawId = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var user = authenticated && Guid.TryParse(rawId, out var id) ? id.ToString() : authenticated ? "Autenticado" : "Anonimo";
        var roles = new[] { "Administrador", "Cajero", "Cliente", "Comercio" };
        var role = authenticated ? roles.FirstOrDefault(context.User.IsInRole) ?? "Sin rol" : "Anonimo";
        var endpoint = context.Request.RouteValues.TryGetValue("controller", out var controller) && context.Request.RouteValues.TryGetValue("action", out var action) ? $"{controller}/{action}" : (context.GetEndpoint() as RouteEndpoint)?.RoutePattern.RawText ?? "Sin ruta";
        using var scope = logger.BeginScope(new Dictionary<string, object>
        {
            ["UserId"] = user,
            ["Role"] = role,
            ["CorrelationId"] = context.TraceIdentifier,
            ["Endpoint"] = endpoint
        });
        context.Response.Headers["X-Correlation-ID"] = context.TraceIdentifier;
        try
        {
            await next(context);
            var status = context.Response.StatusCode;
            logger.Log(status >= 500 ? LogLevel.Error : status >= 400 ? LogLevel.Warning : LogLevel.Information,
                "HTTP {Method} {StatusCode} en {ElapsedMs} ms", context.Request.Method, status, timer.ElapsedMilliseconds);
        }
        catch (Exception exception)
        {
            logger.LogWarning("Solicitud finalizada con excepcion {ErrorType} en {ElapsedMs} ms", exception.GetType().Name, timer.ElapsedMilliseconds);
            throw;
        }
    }
}
