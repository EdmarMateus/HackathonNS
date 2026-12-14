using CadeLabs.Application.Seguranca;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Interfaces;
using Microsoft.IdentityModel.Tokens;

namespace CadeLabs.Api.Seguranca;

/// <summary>Chave de assinatura dos tokens, definida uma vez ao arrancar por <see cref="InicializadorChaveAssinatura"/>.</summary>
public class ChaveAssinaturaJwt
{
    private SymmetricSecurityKey? _chave;

    public OrigemChaveAssinatura? Origem { get; private set; }

    /// <summary>null enquanto não estiver inicializada (os tokens são então recusados, nunca aceites sem verificação).</summary>
    public SymmetricSecurityKey? Chave => _chave;

    public void Definir(byte[] bytes, OrigemChaveAssinatura origem)
    {
        _chave = new SymmetricSecurityKey(bytes) { KeyId = "cadelabs-1" };
        Origem = origem;
    }
}

/// <summary>
/// Decide de onde vem a chave: configuração; senão, em Development/Testing uma chave efémera; em produção uma chave
/// gerada no primeiro arranque e guardada na BD. Nunca falha o arranque por falta de chave: regista um aviso.
/// </summary>
public class InicializadorChaveAssinatura(
    ChaveAssinaturaJwt chave, OpcoesAutenticacao opcoes, IServiceScopeFactory scopes, IHostEnvironment ambiente,
    ILogger<InicializadorChaveAssinatura> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken ct)
    {
        var origem = ChaveAssinatura.Decidir(opcoes.ChaveAssinatura, ModoDemo.Permitido(ambiente));
        switch (origem)
        {
            case OrigemChaveAssinatura.Configuracao:
                chave.Definir(ChaveAssinatura.Ler(opcoes.ChaveAssinatura!), origem);
                break;
            case OrigemChaveAssinatura.Efemera:
                chave.Definir(ChaveAssinatura.Gerar(), origem);
                logger.LogWarning("Autenticacao:ChaveAssinatura não configurada: a usar uma chave efémera (os tokens deixam de valer ao reiniciar).");
                break;
            default:
                await DaBaseDadosAsync(ct);
                break;
        }
    }

    private async Task DaBaseDadosAsync(CancellationToken ct)
    {
        try
        {
            using var scope = scopes.CreateScope();
            var repo = scope.ServiceProvider.GetRequiredService<ISegredoSistemaRepository>();
            var existente = await repo.GetByNomeAsync(ChaveAssinatura.NomeSegredo, ct);
            if (existente is null)
            {
                var gerada = ChaveAssinatura.Gerar();
                await repo.AddAsync(new SegredoSistema { Nome = ChaveAssinatura.NomeSegredo, Valor = Convert.ToBase64String(gerada) }, ct);
                await scope.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync(ct);
                chave.Definir(gerada, OrigemChaveAssinatura.BaseDados);
                logger.LogWarning("Autenticacao:ChaveAssinatura não configurada: gerada uma chave aleatória e guardada na base de dados. " +
                                  "Configure Autenticacao__ChaveAssinatura para a controlar e rodar.");
                return;
            }
            chave.Definir(Convert.FromBase64String(existente.Valor), OrigemChaveAssinatura.BaseDados);
            logger.LogWarning("Autenticacao:ChaveAssinatura não configurada: a usar a chave guardada na base de dados.");
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Sem BD (ou tabela por migrar) a API arranca na mesma: chave efémera e erro no log.
            // TODO(P13d): reler da BD quando dois arranques simultâneos gravam ao mesmo tempo (índice único em Nome).
            chave.Definir(ChaveAssinatura.Gerar(), OrigemChaveAssinatura.Efemera);
            logger.LogError("Não foi possível ler/gravar a chave de assinatura na base de dados ({Tipo}); a usar uma chave efémera.", ex.GetType().Name);
        }
    }

    public Task StopAsync(CancellationToken ct) => Task.CompletedTask;
}
