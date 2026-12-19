using System.Text.Json.Serialization;
using CadeLabs.Api.Infra;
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

// Logs estruturados (JSON numa linha, com o CorrelationId do scope). "Logging:Formato": "simples" volta ao texto.
if (!string.Equals(builder.Configuration["Logging:Formato"], "simples", StringComparison.OrdinalIgnoreCase))
{
    builder.Logging.ClearProviders();
    builder.Logging.AddJsonConsole(o => { o.IncludeScopes = true; o.UseUtcTimestamp = true; o.TimestampFormat = "yyyy-MM-ddTHH:mm:ss.fffZ"; });
}

// Fora de desenvolvimento/testes só as origens https do front (localhost nunca).
var allowedOrigins = OrigensCors.Filtrar(builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [],
    ModoDemo.Permitido(builder.Environment));

builder.Services.AddControllers().AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false)));
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(o =>
{
    o.SchemaFilter<CadeLabs.Api.Swagger.EnumSchemaFilter>();
    o.DocumentFilter<CadeLabs.Api.Swagger.EnumsDoDominioDocumentFilter>();
    o.DocumentFilter<CadeLabs.Api.Importacao.ImportacaoEmMassaDocumentFilter>();
    o.UseAllOfToExtendReferenceSchemas(); // enums anuláveis (ex.: PapelFonte?) aparecem como "nullable"
    // Botão Authorize: cola-se só o access token (o Swagger UI acrescenta "Bearer "). Os [AllowAnonymous] funcionam sem ele.
    var bearer = new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Name = "Authorization",
        Description = "Access token de POST /api/v1/auth/entrar (só o token, sem \"Bearer \").",
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Reference = new Microsoft.OpenApi.Models.OpenApiReference
        {
            Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
            Id = "Bearer"
        }
    };
    o.AddSecurityDefinition("Bearer", bearer);
    o.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement { [bearer] = [] });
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
builder.Services.AddSingleton(builder.Configuration.GetSection("Pacotes").Get<CadeLabs.Application.Configuracao.OpcoesPacotes>() ?? new());
builder.Services.AddSingleton(builder.Configuration.GetSection("Qualidade").Get<CadeLabs.Application.Configuracao.OpcoesQualidade>() ?? new());
// Painéis, referências e campo: secções opcionais, com valores por omissão.
builder.Services.AddSingleton(builder.Configuration.GetSection("Pagamentos").Get<CadeLabs.Application.Configuracao.OpcoesPagamentos>() ?? new());
builder.Services.AddSingleton(builder.Configuration.GetSection("Campo").Get<CadeLabs.Application.Configuracao.OpcoesCampo>() ?? new());
builder.Services.AddSingleton(builder.Configuration.GetSection("Paineis").Get<CadeLabs.Application.Configuracao.OpcoesPaineis>() ?? new());
var opcoesImportacao = builder.Configuration.GetSection("Importacao").Get<CadeLabs.Application.Configuracao.OpcoesImportacao>() ?? new();
builder.Services.AddSingleton(opcoesImportacao);
var opcoesFontesExternas = builder.Configuration.GetSection("FontesExternas").Get<CadeLabs.Application.Configuracao.OpcoesFontesExternas>() ?? new();
builder.Services.AddSingleton(opcoesFontesExternas);
// ERA5 pela Open-Meteo (fecho dos dados, D7): cliente HTTP tipado, host fixo no adaptador; worker nunca em Testing.
builder.Services.AddHttpClient<CadeLabs.Infrastructure.Fontes.Era5OpenMeteoAdapter>(c =>
{
    c.Timeout = TimeSpan.FromSeconds(Math.Max(5, opcoesFontesExternas.TimeoutSegundos * Math.Max(1, opcoesFontesExternas.Tentativas) + 10));
    c.DefaultRequestHeaders.UserAgent.ParseAdd("CadeLabs-Backend/1.0");
});
builder.Services.AddScoped<CadeLabs.Application.Interfaces.IFonteClimaticaAdapter>(sp =>
    sp.GetRequiredService<CadeLabs.Infrastructure.Fontes.Era5OpenMeteoAdapter>());
if (builder.Configuration.GetValue("Eventos:GeracaoAutomaticaActiva", true) && !builder.Environment.IsEnvironment("Testing"))
    builder.Services.AddHostedService<CadeLabs.Api.Infra.WorkerEventosAutomaticos>();
if (opcoesFontesExternas.Era5Activo && !builder.Environment.IsEnvironment("Testing"))
    builder.Services.AddHostedService<CadeLabs.Api.Infra.WorkerFontesExternas>();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddVolumeApi(builder.Configuration); // P1e: trabalhos, uploads, cache, compressão, limitação de pedidos
// Migrações, seed, chave e contas: em segundo plano depois de a porta abrir (fora de Testing), para o /health nunca esperar.
var arranqueEmSegundoPlano = ArranqueExtensions.EmSegundoPlano(builder.Configuration, builder.Environment);
builder.Services.AddSingleton<EstadoArranque>();
if (arranqueEmSegundoPlano) builder.Services.AddHostedService<ArranqueEmSegundoPlano>();
if (ImportacaoInametArranque.Activa(builder.Configuration, builder.Environment)) builder.Services.AddHostedService<ImportacaoInametArranque>();
builder.Services.AddSegurancaApi(builder.Configuration, builder.Environment, arranqueEmSegundoPlano); // P13: JWT, X-Demo-Perfil só em dev/testes, políticas por perfil
builder.Services.AddProteccaoAbuso(builder.Configuration); // P13b: IP real (X-Forwarded-For), limites por conta e bloqueio crescente
builder.Services.AddScoped<EscopoClienteFilter>();
builder.Services.Configure<Microsoft.AspNetCore.Mvc.MvcOptions>(o => o.Filters.AddService<EscopoClienteFilter>());

var app = builder.Build();

if (!arranqueEmSegundoPlano)
{
    // Testing (ou Database:ArranqueEmSegundoPlano=false): como antes, a base fica pronta antes do primeiro pedido.
    await ArranqueEmSegundoPlano.ExecutarUmaVezAsync(app.Services.GetRequiredService<IServiceScopeFactory>(), app.Configuration,
        app.Services.GetRequiredService<EstadoArranque>(), CancellationToken.None);
    app.Services.GetRequiredService<EstadoArranque>().MarcarConcluido();
}

app.UseProxyReverso(); // antes de tudo: HTTPS, limitação de pedidos e sessões vêem o IP e o esquema reais

if (!ModoDemo.Permitido(app.Environment))
{
    app.UseHsts();
    // O Render termina o TLS no proxy: só redirecciona se houver porta HTTPS configurada (HTTPS_PORT / https_port).
    if (!string.IsNullOrEmpty(app.Configuration["HTTPS_PORT"] ?? app.Configuration["https_port"]))
        app.UseHttpsRedirection();
}

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseMiddleware<CabecalhosSegurancaMiddleware>(); // nosniff, Referrer-Policy, frame-ancestors e no-store (também nos erros)
app.UseSaudeEArranque(); // /health: 200 já aqui (sem BD, autenticação nem limitação); 503 imediato enquanto a base arranca
app.UseResponseCompression();
app.UseMiddleware<ErrorHandlingMiddleware>();
app.UseCors();
// Swagger antes da autenticação: a política de reserva também se aplica a pedidos sem endpoint.
if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("Swagger:Enabled"))
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthentication();
app.UseMiddleware<ActorMiddleware>();
app.UseAuthorization();
app.UseRateLimiter();

app.MapControllers();
app.MapGet("/health", () => Results.Ok(new { status = "ok" })).AllowAnonymous();            // respondido antes, em UseSaudeEArranque
app.MapGet("/ready", async (AppDbContext db, CancellationToken ct) =>      // confirma a BD
    await db.Database.CanConnectAsync(ct) ? Results.Ok(new { status = "ready" }) : Results.StatusCode(503)).AllowAnonymous();
app.MapGet("/health/ready", SaudeEndpoints.ProntoAsync).AllowAnonymous();  // BD + worker de trabalhos

app.Run();

/// <summary>Visível para os testes de integração (WebApplicationFactory).</summary>
public partial class Program;
