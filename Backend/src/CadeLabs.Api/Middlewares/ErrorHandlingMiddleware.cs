using System.Text.Json;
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
        catch (RegraNegocioException ex) { await WriteValidacaoAsync(context, ex, 422, "Recusado pelas regras do produto"); }
        catch (ValidacaoException ex) { await WriteValidacaoAsync(context, ex); }
        catch (AutenticacaoException ex) { await WriteAsync(context, 401, ex.Message, ex.Codigo); }
        catch (LimiteTentativasException ex)
        {
            context.Response.Headers.RetryAfter = ex.Segundos.ToString();
            await WriteAsync(context, 429, ex.Message, ex.Codigo);
        }
        catch (ConflitoException ex) { await WriteAsync(context, 409, ex.Message, ex.Codigo); }
        catch (DomainException ex) { await WriteAsync(context, 400, ex.Message); }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unhandled error at {Path}", context.Request.Path);
            await WriteAsync(context, 500, "Ocorreu um erro inesperado.");
        }
    }

    /// <summary>400 com a lista de erros por campo e o código estável em "codigo".</summary>
    private static Task WriteValidacaoAsync(HttpContext context, ValidacaoException ex, int status = 400, string titulo = "Pedido inválido")
    {
        context.Response.StatusCode = status;
        var problema = new ValidationProblemDetails(ex.Erros.ToDictionary(e => e.Key, e => e.Value))
        {
            Status = status,
            Title = titulo,
            Detail = ex.Message
        };
        problema.Extensions["codigo"] = ex.Codigo;
        return EscreverAsync(context, problema);
    }

    private static Task WriteAsync(HttpContext context, int status, string detail, string? codigo = null)
    {
        context.Response.StatusCode = status;
        var problema = new ProblemDetails { Status = status, Detail = detail };
        if (codigo is not null) problema.Extensions["codigo"] = codigo;
        return EscreverAsync(context, problema);
    }

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    /// <summary>Serializa para texto (não para o PipeWriter): funciona igual em qualquer servidor/runtime.</summary>
    private static Task EscreverAsync<T>(HttpContext context, T problema) where T : ProblemDetails
    {
        context.Response.ContentType = "application/problem+json; charset=utf-8";
        return context.Response.WriteAsync(JsonSerializer.Serialize(problema, Json));
    }
}