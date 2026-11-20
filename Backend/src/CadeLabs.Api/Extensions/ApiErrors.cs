using CadeLabs.Application.Exceptions;

namespace CadeLabs.Api.Extensions;
public static class ApiErrors
{
    public static void UseApiErrors(this WebApplication app)
    {
        app.Use(async (context, next) =>
        {
            // Generate internally; do not trust arbitrary correlation headers from callers.
            context.TraceIdentifier = Guid.NewGuid().ToString("N");
            context.Response.Headers["X-Correlation-ID"] = context.TraceIdentifier;
            try
            {
                await next(context);
            }
            catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
            {
                // Caller disconnected; do not attempt to write another response.
            }
            catch (RegraDeNegocioException exception)
            {
                await Results.Problem(statusCode: 400, title: "Parâmetros inválidos", detail: exception.Message).ExecuteAsync(context);
            }
            catch (Exception exception)
            {
                app.Logger.LogError("Request failed. ExceptionType: {ExceptionType}; CorrelationId: {CorrelationId}", exception.GetType().Name, context.TraceIdentifier);
                if (context.Response.HasStarted) throw;
                context.Response.StatusCode = StatusCodes.Status500InternalServerError;
                await Results.Problem(statusCode: 500, title: "Ocorreu um erro interno.").ExecuteAsync(context);
            }
        });
        app.UseStatusCodePages(async status =>
        {
            var context = status.HttpContext;
            await Results.Problem(statusCode: context.Response.StatusCode, title: "Pedido não disponível.").ExecuteAsync(context);
        });
    }
}
