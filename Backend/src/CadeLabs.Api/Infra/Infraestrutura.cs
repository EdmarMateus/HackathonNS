using System.Security.Cryptography;
using System.Text.Json;
using System.Threading.RateLimiting;
using CadeLabs.Api.Seguranca;
using CadeLabs.Application.Configuracao;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Trabalhos;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace CadeLabs.Api.Infra;

/// <summary>
/// CorrelationId por pedido: usa o X-Correlation-Id recebido (se for seguro) ou cria um, devolve-o na resposta e põe-no no
/// scope dos logs. Os logs nunca levam corpos de pedidos nem cabeçalhos.
/// </summary>
public class CorrelationIdMiddleware(RequestDelegate next, ILogger<CorrelationIdMiddleware> logger)
{
    public const string Cabecalho = "X-Correlation-Id";

    public async Task InvokeAsync(HttpContext context)
    {
        var recebido = context.Request.Headers[Cabecalho].ToString();
        var id = recebido.Length is > 0 and <= 64 && recebido.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_')
            ? recebido
            : Guid.NewGuid().ToString("N");
        context.TraceIdentifier = id;
        context.Response.Headers[Cabecalho] = id;
        using (logger.BeginScope(new Dictionary<string, object> { ["CorrelationId"] = id }))
            await next(context);
    }
}

/// <summary>
/// Cache em memória de curta duração e ETag (resposta 304 se o cliente já tem a versão). A chave inclui a versão do recurso,
/// por isso uma mudança invalida-a logo; o resto expira em OpcoesConsultas.CacheSegundos.
/// </summary>
public class CacheCurtaAttribute : TypeFilterAttribute
{
    public CacheCurtaAttribute(string recurso) : base(typeof(CacheCurtaFiltro)) => Arguments = [recurso];
}

public class CacheCurtaFiltro(string recurso, IMemoryCache cache, IVersoesRecursos versoes, OpcoesConsultas opcoes,
    IOptions<JsonOptions> json) : IAsyncActionFilter
{
    private record Entrada(byte[] Corpo, string ETag);

    public async Task OnActionExecutionAsync(ActionExecutingContext ctx, ActionExecutionDelegate next)
    {
        var pedido = ctx.HttpContext.Request;
        var chave = $"{recurso}:{versoes.Versao(recurso)}:{pedido.Path}{pedido.QueryString}";
        if (cache.TryGetValue(chave, out Entrada? e) && e is not null)
        {
            ctx.Result = Responder(ctx.HttpContext, e);
            return;
        }
        var feito = await next();
        if (feito.Exception is not null || feito.Result is not ObjectResult { Value: { } valor } r || r.StatusCode is not (null or 200)) return;
        var corpo = JsonSerializer.SerializeToUtf8Bytes(valor, valor.GetType(), json.Value.JsonSerializerOptions);
        e = new Entrada(corpo, $"\"{Convert.ToHexString(SHA256.HashData(corpo))[..32].ToLowerInvariant()}\"");
        if (opcoes.CacheSegundos > 0) cache.Set(chave, e, TimeSpan.FromSeconds(opcoes.CacheSegundos));
        feito.Result = Responder(ctx.HttpContext, e);
    }

    private static IActionResult Responder(HttpContext http, Entrada e)
    {
        http.Response.Headers.ETag = e.ETag;
        http.Response.Headers.CacheControl = "no-cache";
        var inm = http.Request.Headers.IfNoneMatch.ToString();
        if (inm.Length > 0 && inm.Split(',').Select(x => x.Trim()).Any(x => x == e.ETag || x == "*" || x == "W/" + e.ETag))
            return new StatusCodeResult(StatusCodes.Status304NotModified);
        return new FileContentResult(e.Corpo, "application/json; charset=utf-8");
    }
}

/// <summary>Worker da fila de trabalhos. Um trabalho nunca corre dentro de um pedido HTTP.</summary>
public class WorkerTrabalhos(MotorTrabalhos motor, ILogger<WorkerTrabalhos> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Yield();
        logger.LogInformation("Worker de trabalhos {Worker} a arrancar", motor.WorkerId);
        await motor.CorrerAsync(stoppingToken);
        logger.LogInformation("Worker de trabalhos {Worker} parado", motor.WorkerId);
    }
}

public static class InfraestruturaExtensions
{
    public static IServiceCollection AddVolumeApi(this IServiceCollection services, IConfiguration configuracao)
    {
        var trabalhos = configuracao.GetSection("Trabalhos").Get<OpcoesTrabalhos>() ?? new();
        var uploads = configuracao.GetSection("Uploads").Get<OpcoesUploads>() ?? new();
        services.AddSingleton(trabalhos);
        services.AddSingleton(uploads);
        services.AddSingleton(configuracao.GetSection("Climatologia").Get<OpcoesClimatologia>() ?? new());
        services.AddSingleton(configuracao.GetSection("Consultas").Get<OpcoesConsultas>() ?? new());

        services.AddMemoryCache();
        services.AddSingleton<MotorTrabalhos>();
        services.AddSingleton<IEstadoWorker>(sp => sp.GetRequiredService<MotorTrabalhos>());
        if (trabalhos.WorkerActivo) services.AddHostedService<WorkerTrabalhos>();

        services.AddResponseCompression(o =>
        {
            o.Providers.Add<Microsoft.AspNetCore.ResponseCompression.BrotliCompressionProvider>();
            o.Providers.Add<Microsoft.AspNetCore.ResponseCompression.GzipCompressionProvider>();
            o.MimeTypes = Microsoft.AspNetCore.ResponseCompression.ResponseCompressionDefaults.MimeTypes
                .Concat(["application/problem+json", "application/geo+json", "text/csv"]);
        });

        services.AddRateLimiter(o =>
        {
            o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            o.AddPolicy(Politicas.LimiteUploads, http =>
            {
                var actor = http.RequestServices.GetRequiredService<ActorContext>();
                var chave = $"{actor.Perfil}:{actor.Nome}:{http.Connection.RemoteIpAddress}";
                return RateLimitPartition.GetFixedWindowLimiter(chave, _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = Math.Max(1, uploads.PedidosPorMinuto), Window = TimeSpan.FromMinutes(1), QueueLimit = 0
                });
            });
            o.OnRejected = async (c, ct) =>
            {
                c.HttpContext.Response.Headers.RetryAfter = "60";
                c.HttpContext.Response.ContentType = "application/problem+json; charset=utf-8";
                // A mensagem depende da política do endpoint (uploads ou endpoints públicos de autenticação).
                var politica = c.HttpContext.GetEndpoint()?.Metadata.GetMetadata<EnableRateLimitingAttribute>()?.PolicyName;
                var detalhe = politica == Politicas.LimitePublico
                    ? $"No máximo {c.HttpContext.RequestServices.GetRequiredService<OpcoesAutenticacao>().PedidosPublicosPorMinuto} pedidos por minuto deste endereço. Tente dentro de 60 s."
                    : $"No máximo {uploads.PedidosPorMinuto} uploads por minuto. Tente dentro de 60 s.";
                var p = new ProblemDetails { Status = 429, Title = "Demasiados pedidos", Detail = detalhe };
                p.Extensions["codigo"] = "LIMITE_PEDIDOS";
                await c.HttpContext.Response.WriteAsync(JsonSerializer.Serialize(p, new JsonSerializerOptions(JsonSerializerDefaults.Web)), ct);
            };
        });
        return services;
    }
}
