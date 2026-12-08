using Application.Models;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
namespace WebAPI.Services;
public class ApiExceptionHandler(ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context,Exception exception,CancellationToken cancellationToken)
    {
        var status=exception switch {ApiError e=>e.Status, FluentValidation.ValidationException=>400,InvalidOperationException=>400,Microsoft.EntityFrameworkCore.DbUpdateException=>409,_=>500};
        if(status==500)logger.LogError("Error no controlado {Type} {Trace}",exception.GetType().Name,context.TraceIdentifier);
        var detail=status>=500&&status!=503?"Error interno.":status==409&&exception is not ApiError?"Conflicto de datos.":exception.Message;
        context.Response.StatusCode=status;await context.Response.WriteAsJsonAsync(new ProblemDetails{Status=status,Title=Microsoft.AspNetCore.WebUtilities.ReasonPhrases.GetReasonPhrase(status),Detail=detail,Instance=context.Request.Path},options:null,contentType:"application/problem+json",cancellationToken:cancellationToken);return true;
    }
}