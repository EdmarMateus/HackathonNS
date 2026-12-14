using System.Text.Json.Serialization;
using CadeLabs.Api.Middlewares;
using CadeLabs.Api.Seguranca;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application;
using CadeLabs.Infrastructure;
using CadeLabs.Infrastructure.Persistence;
using CadeLabs.Infrastructure.Persistence.Seed;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// O Render injecta a porta em PORT
var port = Environment.GetEnvironmentVariable("PORT");
if (!string.IsNullOrWhiteSpace(port))
    builder.WebHost.UseUrls($"http://0.0.0.0:{port}");

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];

builder.Services.AddControllers().AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false)));
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(o =>
{
    o.SchemaFilter<CadeLabs.Api.Swagger.EnumSchemaFilter>();
    o.DocumentFilter<CadeLabs.Api.Swagger.EnumsDoDominioDocumentFilter>();
    o.UseAllOfToExtendReferenceSchemas(); // enums anuláveis (ex.: PapelFonte?) aparecem como "nullable"
});
builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
    policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod()));
builder.Services.AddScoped<ActorContext>();
builder.Services.AddScoped<IActorContext>(sp => sp.GetRequiredService<ActorContext>());
builder.Services.AddApplication();
builder.Services.AddSingleton(builder.Configuration.GetSection("Cobertura").Get<CadeLabs.Application.Configuracao.OpcoesCobertura>() ?? new());
builder.Services.AddSingleton(builder.Configuration.GetSection("Observacoes").Get<CadeLabs.Application.Configuracao.OpcoesObservacoes>() ?? new());
builder.Services.AddSingleton(builder.Configuration.GetSection("FonteSimulada").Get<CadeLabs.Application.Configuracao.OpcoesFonteSimulada>() ?? new());
builder.Services.AddSingleton(builder.Configuration.GetSection("Onboarding").Get<CadeLabs.Application.Configuracao.OpcoesOnboarding>() ?? new());
builder.Services.AddInfrastructure(builder.Configuration);

var app = builder.Build();

if (app.Configuration.GetValue<bool>("Database:ApplyMigrationsOnStartup"))
{
    using var scope = app.Services.CreateScope();
    await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
    await scope.ServiceProvider.GetRequiredService<DadosReferenciaSeeder>().SeedAsync(); // depois das migrações
}

app.UseMiddleware<ErrorHandlingMiddleware>();
app.UseCors();
app.UseMiddleware<DemoActorMiddleware>();

if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("Swagger:Enabled"))
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapControllers();
app.MapGet("/health", () => Results.Ok(new { status = "ok" }));            // não toca na BD
app.MapGet("/ready", async (AppDbContext db, CancellationToken ct) =>      // confirma a BD
    await db.Database.CanConnectAsync(ct) ? Results.Ok(new { status = "ready" }) : Results.StatusCode(503));

app.Run();

/// <summary>Visível para os testes de integração (WebApplicationFactory).</summary>
public partial class Program;
