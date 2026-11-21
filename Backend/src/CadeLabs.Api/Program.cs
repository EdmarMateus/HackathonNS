using CadeLabs.Api.Extensions;
using CadeLabs.Application;
using CadeLabs.Infrastructure;
using CadeLabs.Infrastructure.Integrations;
using System.Diagnostics;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Infrastructure.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddHttpClient<NasaPowerClient>(client => client.Timeout = TimeSpan.FromSeconds(45));
builder.Services.AddApiControllers();
builder.Services.AddJwtAuthentication(builder.Configuration, builder.Environment);
builder.Services.AddCors(options => options.AddPolicy("Frontend", policy =>
    policy.WithOrigins("https://agro-yeto-prod-eight.vercel.app", "http://localhost:5173", "http://127.0.0.1:5173")
        .AllowAnyHeader().AllowAnyMethod()));
builder.Services.AddProblemDetails(options => options.CustomizeProblemDetails = context =>
    context.ProblemDetails.Extensions["correlationId"] = context.HttpContext.TraceIdentifier);
builder.Logging.ClearProviders();
builder.Logging.AddSimpleConsole(options =>
{
    options.SingleLine = true;
    options.TimestampFormat = "yyyy-MM-dd HH:mm:ss ";
});
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.OperationFilter<RespostaRealSwaggerFilter>();
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "JWT devolvido por POST /api/v1/autenticacao/entrar"
    });
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        { new OpenApiSecurityScheme { Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" } }, Array.Empty<string>() }
    });
});
var app = builder.Build();
var useInMemoryDemo = string.IsNullOrWhiteSpace(app.Configuration.GetConnectionString("DefaultConnection"));
if (useInMemoryDemo)
{
    app.Configuration["Demo:UseInMemoryDatabase"] = "true";
    app.Configuration["Demo:Enabled"] = "true";
    app.Logger.LogWarning("No database connection configured. Running with volatile in-memory demo storage; data will be lost when this process restarts.");
}

if (!useInMemoryDemo && builder.Configuration.GetValue<bool>("Bootstrap:SeedEnabled"))
{
    try
    {
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        if (await db.Database.CanConnectAsync() && !(await db.Database.GetPendingMigrationsAsync()).Any())
        {
            await SeedRoleUser("Gestor", PerfilUtilizadorEnum.Gestor);
            await SeedRoleUser("Operador", PerfilUtilizadorEnum.Operador);
            await db.SaveChangesAsync();
        }
        else app.Logger.LogWarning("Role bootstrap skipped: database is unreachable or migrations are pending.");

        async Task SeedRoleUser(string roleKey, PerfilUtilizadorEnum profile)
        {
            var email = builder.Configuration[$"Bootstrap:{roleKey}:Email"]?.Trim().ToLowerInvariant();
            var password = builder.Configuration[$"Bootstrap:{roleKey}:Password"];
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password)) return;
            if (await db.Set<Utilizador>().AnyAsync(x => x.Perfil == profile)) return;
            var user = Utilizador.Criar(Guid.NewGuid(), null, roleKey, email, "pending", profile, DateTimeOffset.UtcNow);
            user = Utilizador.Criar(user.Id, null, roleKey, email, new PasswordHasher<Utilizador>().HashPassword(user, password), profile, DateTimeOffset.UtcNow);
            db.Add(user);
        }
    }
    catch (Exception ex)
    {
        app.Logger.LogError("Role bootstrap failed. ExceptionType: {ExceptionType}", ex.GetType().Name);
    }
}

app.UseCors("Frontend");

app.Use(async (context, next) =>
{
    var timer = Stopwatch.StartNew();
    try
    {
        await next(context);
    }
    finally
    {
        timer.Stop();
        app.Logger.LogInformation("{Method} {Path} responded {StatusCode} in {ElapsedMilliseconds} ms; CorrelationId: {CorrelationId}",
            context.Request.Method, context.Request.Path, context.Response.StatusCode, timer.ElapsedMilliseconds,
            context.TraceIdentifier);
    }
});
app.UseApiErrors();
app.UseAuthentication();
app.UseAuthorization();
if (app.Environment.IsDevelopment() || useInMemoryDemo)
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
app.MapFoundationHealth();
app.MapControllers();
app.Run();

public partial class Program { }
