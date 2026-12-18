using CadeLabs.Api.Seguranca;
using CadeLabs.Infrastructure.Persistence;
using CadeLabs.Infrastructure.Persistence.Seed;
using Microsoft.EntityFrameworkCore;

namespace CadeLabs.Api.Infra;

/// <summary>
/// Estado do arranque da base (migrações, seed, chave de assinatura, contas iniciais). Enquanto não acaba, /health responde
/// na mesma (liveness), /health/ready dá 503 e os outros pedidos recebem 503 com Retry-After, sem esperar.
/// </summary>
public class EstadoArranque
{
    private readonly TaskCompletionSource _concluido = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public bool Concluido => _concluido.Task.IsCompleted;
    public string Etapa { get; internal set; } = "a aguardar";
    public void MarcarConcluido() { Etapa = "concluido"; _concluido.TrySetResult(); }
    public Task AguardarAsync(CancellationToken ct) => _concluido.Task.WaitAsync(ct);
}

/// <summary>
/// Trabalho pesado de arranque, depois de o servidor estar a ouvir (o plano gratuito da Render tem 0,1 CPU: feito antes,
/// atrasava a porta e o health check expirava). Ordem: migrações → seed → chave de assinatura → contas iniciais.
/// Uma falha (BD indisponível) não pára o processo: regista o erro e tenta de novo com espera crescente.
/// </summary>
public class ArranqueEmSegundoPlano(IServiceScopeFactory scopes, IHostApplicationLifetime ciclo, IConfiguration config,
    EstadoArranque estado, InicializadorChaveAssinatura chave, SemeadorContas contas, ILogger<ArranqueEmSegundoPlano> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Só depois de o Kestrel estar a ouvir: o arranque nunca atrasa a porta nem o /health.
        var aOuvir = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using (ciclo.ApplicationStarted.Register(() => aOuvir.TrySetResult()))
        using (stoppingToken.Register(() => aOuvir.TrySetCanceled()))
        {
            try { await aOuvir.Task; }
            catch (OperationCanceledException) { return; }
        }

        var espera = TimeSpan.FromSeconds(5);
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ExecutarUmaVezAsync(scopes, config, estado, stoppingToken);
                estado.Etapa = "chave";
                await chave.StartAsync(stoppingToken);
                estado.Etapa = "contas";
                await contas.StartAsync(stoppingToken);
                estado.MarcarConcluido();
                logger.LogInformation("Arranque da base concluído.");
                return;
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { return; }
            catch (Exception e)
            {
                logger.LogError("Arranque da base falhou na etapa {Etapa} ({Tipo}); nova tentativa em {Segundos} s.",
                    estado.Etapa, e.GetType().Name, (int)espera.TotalSeconds);
            }
            try { await Task.Delay(espera, stoppingToken); }
            catch (OperationCanceledException) { return; }
            espera = TimeSpan.FromSeconds(Math.Min(60, espera.TotalSeconds * 2));
        }
    }

    /// <summary>Migrações (se Database:ApplyMigrationsOnStartup) e seed dos dados de referência.</summary>
    public static async Task ExecutarUmaVezAsync(IServiceScopeFactory scopes, IConfiguration config, EstadoArranque estado, CancellationToken ct)
    {
        if (!config.GetValue<bool>("Database:ApplyMigrationsOnStartup")) return;
        using var scope = scopes.CreateScope();
        estado.Etapa = "migracoes";
        await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync(ct);
        estado.Etapa = "seed";
        await scope.ServiceProvider.GetRequiredService<DadosReferenciaSeeder>().SeedAsync(); // depois das migrações
    }
}

public static class ArranqueExtensions
{
    /// <summary>Database:ArranqueEmSegundoPlano (por omissão ligado fora de Testing, onde os testes querem a base pronta).</summary>
    public static bool EmSegundoPlano(IConfiguration config, IHostEnvironment ambiente) =>
        config.GetValue("Database:ArranqueEmSegundoPlano", !ambiente.IsEnvironment("Testing"));

    /// <summary>
    /// Liveness: GET/HEAD /health respondem 200 aqui, antes de compressão, CORS, autenticação, autorização, limitação de
    /// pedidos e de qualquer acesso à base. Vem depois do CorrelationId e dos cabeçalhos de segurança (baratos).
    /// Outros pedidos, enquanto o arranque da base não acaba: 503 imediato (excepto /health/ready e /swagger).
    /// </summary>
    public static IApplicationBuilder UseSaudeEArranque(this IApplicationBuilder app)
    {
        var estado = app.ApplicationServices.GetRequiredService<EstadoArranque>();
        return app.Use((context, next) =>
        {
            var caminho = context.Request.Path;
            if (caminho.Equals("/health", StringComparison.OrdinalIgnoreCase)
                && (HttpMethods.IsGet(context.Request.Method) || HttpMethods.IsHead(context.Request.Method)))
            {
                context.Response.StatusCode = StatusCodes.Status200OK;
                context.Response.ContentType = "application/json; charset=utf-8";
                return HttpMethods.IsHead(context.Request.Method) ? Task.CompletedTask : context.Response.WriteAsync("{\"status\":\"ok\"}");
            }
            if (!estado.Concluido
                && !caminho.StartsWithSegments("/health", StringComparison.OrdinalIgnoreCase)
                && !caminho.StartsWithSegments("/swagger", StringComparison.OrdinalIgnoreCase))
            {
                context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
                context.Response.Headers.RetryAfter = "10";
                context.Response.ContentType = "application/problem+json; charset=utf-8";
                return context.Response.WriteAsync(
                    "{\"status\":503,\"title\":\"A iniciar\",\"detail\":\"A API está a preparar a base de dados. Tente dentro de alguns segundos.\",\"codigo\":\"A_INICIAR\"}");
            }
            return next(context);
        });
    }
}
