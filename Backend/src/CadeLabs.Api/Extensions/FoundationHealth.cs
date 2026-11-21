using Microsoft.EntityFrameworkCore;
using CadeLabs.Infrastructure.Data;
namespace CadeLabs.Api.Extensions;
public static class FoundationHealth
{
    public static void MapFoundationHealth(this WebApplication app)
    {
        app.MapGet("/api/v1/health", () => Results.Ok(new { status = "ok" }))
            .WithName("Health");
        app.MapGet("/api/v1/ready", async (HttpContext context, IConfiguration configuration) =>
        {
            if (configuration.GetValue<bool>("Demo:UseInMemoryDatabase") &&
                string.IsNullOrWhiteSpace(configuration.GetConnectionString("DefaultConnection")))
                return Results.Ok(new { status = "ready", storage = "in-memory-demo", persistent = false });

            if (string.IsNullOrWhiteSpace(configuration.GetConnectionString("DefaultConnection")))
            {
                app.Logger.LogWarning("Readiness: ConnectionStrings__DefaultConnection is missing. CorrelationId: {CorrelationId}", context.TraceIdentifier);
                return Results.Problem(statusCode: 503, title: "Configure ConnectionStrings__DefaultConnection.",
                    extensions: new Dictionary<string, object?> { ["code"] = "DATABASE_NOT_CONFIGURED" });
            }
            try
            {
                var db = context.RequestServices.GetRequiredService<AppDbContext>();
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(context.RequestAborted);
                timeout.CancelAfter(TimeSpan.FromSeconds(3));
                if (!await db.Database.CanConnectAsync(timeout.Token))
                {
                    app.Logger.LogWarning("Readiness: database connection failed. CorrelationId: {CorrelationId}", context.TraceIdentifier);
                    return Unavailable(context);
                }
                var pending = await db.Database.GetPendingMigrationsAsync(timeout.Token);
                if (pending.Any())
                {
                    app.Logger.LogWarning("Readiness: {PendingMigrationCount} migration(s) pending. CorrelationId: {CorrelationId}", pending.Count(), context.TraceIdentifier);
                    return Unavailable(context);
                }
                return Results.Ok(new { status = "ready" });
            }
            catch (Exception exception) when (!context.RequestAborted.IsCancellationRequested)
            {
                app.Logger.LogError("Readiness: dependency check failed with {ExceptionType}. CorrelationId: {CorrelationId}", exception.GetType().Name, context.TraceIdentifier);
                return Unavailable(context);
            }
        }).WithName("Ready").Produces(StatusCodes.Status200OK).Produces(StatusCodes.Status503ServiceUnavailable);
    }
    private static IResult Unavailable(HttpContext context) => Results.Problem(statusCode: 503,
        title: "A base de dados ou as migrações não estão prontas.",
        extensions: new Dictionary<string, object?> { ["code"] = "DEPENDENCY_UNAVAILABLE", ["correlationId"] = context.TraceIdentifier });
}
