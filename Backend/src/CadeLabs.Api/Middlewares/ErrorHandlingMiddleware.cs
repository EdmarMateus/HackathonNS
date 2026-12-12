using CadeLabs.Domain.Exceptions;
using Microsoft.AspNetCore.Mvc;

namespace CadeLabs.Api.Middlewares;

public class ErrorHandlingMiddleware(RequestDelegate next, ILogger<ErrorHandlingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try { await next(context); }
        catch (NotFoundException ex) { await WriteAsync(context, 404, ex.Message); }
        catch (AccaoNaoPermitidaException ex) { await WriteAsync(context, 403, ex.Message); }
        catch (DomainException ex) { await WriteAsync(context, 400, ex.Message); }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unhandled error at {Path}", context.Request.Path);
            await WriteAsync(context, 500, "Ocorreu um erro inesperado.");
        }
    }

    private static Task WriteAsync(HttpContext context, int status, string detail)
    {
        context.Response.StatusCode = status;
        return context.Response.WriteAsJsonAsync(new ProblemDetails { Status = status, Detail = detail });
    }
}