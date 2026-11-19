using CadeLabs.Infrastructure;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDbContext<CadeLabsDbContext>((services, options) =>
{
    var connectionString = services.GetRequiredService<IConfiguration>().GetConnectionString("Database")
        ?? throw new InvalidOperationException("Configure ConnectionStrings__Database.");
    options.UseNpgsql(connectionString, postgres => postgres.UseNetTopologySuite());
});
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
var app = builder.Build();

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
    catch (Exception)
    {
        app.Logger.LogError("Request failed. CorrelationId: {CorrelationId}", context.TraceIdentifier);
        if (context.Response.HasStarted) throw;
        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        await context.Response.WriteAsJsonAsync(new
        {
            error = new { code = "INTERNAL_ERROR", message = "Ocorreu um erro interno.", correlationId = context.TraceIdentifier }
        });
    }
});
app.UseStatusCodePages(async status =>
{
    var context = status.HttpContext;
    await context.Response.WriteAsJsonAsync(new
    {
        error = new { code = $"HTTP_{context.Response.StatusCode}", message = "Pedido não disponível.", correlationId = context.TraceIdentifier }
    });
});
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
app.MapGet("/api/v1/health", () => Results.Ok(new { status = "ok" }))
    .WithName("Health");
app.MapGet("/api/v1/ready", async (CadeLabsDbContext db, HttpContext context) =>
{
    try
    {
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
app.Run();

static IResult Unavailable(HttpContext context) => Results.Json(new
{
    error = new { code = "DEPENDENCY_UNAVAILABLE", message = "A base de dados, PostGIS ou as migrações não estão prontos.", correlationId = context.TraceIdentifier }
}, statusCode: StatusCodes.Status503ServiceUnavailable);

public partial class Program { }
