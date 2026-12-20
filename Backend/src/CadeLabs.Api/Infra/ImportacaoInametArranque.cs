using CadeLabs.Infrastructure.Persistence;
using CadeLabs.Infrastructure.Persistence.Seed;
using Npgsql;

namespace CadeLabs.Api.Infra;

/// <summary>
/// Garante os dados essenciais (produtos, fontes e parâmetros das culturas) e importa data/INAMET depois de a base estar pronta, sem atrasar a API nem o /health. Não depende de Database:ApplyMigrationsOnStartup
/// (desligado em produção, onde o seed não corre). Uma falha nunca pára o processo: regista-se e tenta-se de novo.
/// </summary>
public class ImportacaoInametArranque(IServiceScopeFactory scopes, EstadoArranque estado, IConfiguration config, IHostEnvironment ambiente,
    ILogger<ImportacaoInametArranque> logger) : BackgroundService
{
    private const int Tentativas = 3;

    /// <summary>Inamet:ImportarNoArranque; por omissão ligado fora de Testing.</summary>
    public static bool Activa(IConfiguration config, IHostEnvironment ambiente) => config.GetValue("Inamet:ImportarNoArranque", !ambiente.IsEnvironment("Testing"));

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        try
        {
            await estado.AguardarAsync(ct);
            if (ambiente.IsDevelopment() && !BaseLocal())
            {
                logger.LogWarning("INAMET: API em desenvolvimento ligada a uma base remota; o seed e a importação não correm, para não escrever nela.");
                return;
            }
            for (var i = 1; i <= Tentativas; i++)
            {
                try
                {
                    using var scope = scopes.CreateScope();
                    await scope.ServiceProvider.GetRequiredService<DadosReferenciaSeeder>().SeedEssencialAsync(ct);
                    await scope.ServiceProvider.GetRequiredService<InametSeeder>().ImportarAsync(ct);
                    return;
                }
                catch (Exception e) when (e is not OperationCanceledException)
                {
                    logger.LogError(e, "Arranque dos dados: o seed essencial ou a importação do INAMET falhou (tentativa {Tentativa} de {Total}).", i, Tentativas);
                }
                if (i < Tentativas) await Task.Delay(TimeSpan.FromSeconds(30 * i), ct);
            }
        }
        catch (OperationCanceledException) { }
    }

    private bool BaseLocal() => new NpgsqlConnectionStringBuilder(ConnectionStringResolver.Resolve(config)).Host is "localhost" or "127.0.0.1" or "::1";
}
