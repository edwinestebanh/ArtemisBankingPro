using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Infrastructure;

public class WebError(ILogger<WebError> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        logger.LogError("Error no controlado {ErrorType}. Correlacion {Trace}", exception.GetType().Name, context.TraceIdentifier);
        await Results.Problem(title: "Error interno", statusCode: 500).ExecuteAsync(context);
        return true;
    }
}