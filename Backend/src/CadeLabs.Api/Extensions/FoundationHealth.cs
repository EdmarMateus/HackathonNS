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
                if (!await db.Database.CanConnectAsync(timeout.Token) ||
                    (await db.Database.GetPendingMigrationsAsync(timeout.Token)).Any())
                    return Unavailable(context);
                await db.Database.ExecuteSqlRawAsync("SELECT PostGIS_Version()", timeout.Token);
                return Results.Ok(new { status = "ready" });
            }
            catch (Exception) when (!context.RequestAborted.IsCancellationRequested)
            {
                return Unavailable(context);
            }
        }).WithName("Ready").Produces(StatusCodes.Status200OK).Produces(StatusCodes.Status503ServiceUnavailable);
    }
    private static IResult Unavailable(HttpContext context) => Results.Problem(statusCode: 503,
        title: "A base de dados, PostGIS ou as migrações não estão prontos.",
        extensions: new Dictionary<string, object?> { ["code"] = "DEPENDENCY_UNAVAILABLE", ["correlationId"] = context.TraceIdentifier });
}
