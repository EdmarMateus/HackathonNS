using CadeLabs.Application.Seguranca;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Interfaces;
using Microsoft.IdentityModel.Tokens;

namespace CadeLabs.Api.Seguranca;

/// <summary>
/// Chaves de assinatura: a actual (assina) e a anterior (só valida), cada uma com o seu kid. Definidas ao arrancar por
/// <see cref="InicializadorChaveAssinatura"/> e trocadas por <see cref="RotacaoChaveAssinatura"/>.
/// </summary>
public class ChaveAssinaturaJwt
{
    private volatile Estado? _estado;

    private sealed record Estado(SymmetricSecurityKey Actual, SymmetricSecurityKey? Anterior, OrigemChaveAssinatura Origem);

    public OrigemChaveAssinatura? Origem => _estado?.Origem;

    /// <summary>Chave que assina. null enquanto não estiver inicializada (os tokens são então recusados).</summary>
    public SymmetricSecurityKey? Chave => _estado?.Actual;

    public SymmetricSecurityKey? Anterior => _estado?.Anterior;

    /// <summary>Chaves aceites na validação: com kid, só a que tem esse kid; sem kid, as duas.</summary>
    public IEnumerable<SecurityKey> ParaValidar(string? kid)
    {
        var e = _estado;
        if (e is null) return [];
        var todas = e.Anterior is null ? new[] { e.Actual } : new[] { e.Actual, e.Anterior };
        return string.IsNullOrEmpty(kid) ? todas : todas.Where(k => k.KeyId == kid).ToArray();
    }

    public void Definir(byte[] actual, OrigemChaveAssinatura origem, byte[]? anterior = null) =>
        _estado = new Estado(Criar(actual), anterior is null ? null : Criar(anterior), origem);

    private static SymmetricSecurityKey Criar(byte[] bytes) => new(bytes) { KeyId = ChaveAssinatura.Kid(bytes) };
}

/// <summary>
/// Decide de onde vêm as chaves: configuração (Autenticacao:ChaveAssinatura e, opcional, ChaveAssinaturaAnterior);
/// senão, em Development/Testing uma chave efémera; em produção as chaves guardadas em segredos_sistema (geradas no
/// primeiro arranque). Nunca falha o arranque por falta de chave: regista um aviso.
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
                chave.Definir(ChaveAssinatura.Ler(opcoes.ChaveAssinatura!), origem,
                    string.IsNullOrWhiteSpace(opcoes.ChaveAssinaturaAnterior) ? null : ChaveAssinatura.Ler(opcoes.ChaveAssinaturaAnterior));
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
            var anterior = await repo.GetByNomeAsync(ChaveAssinatura.NomeSegredoAnterior, ct);
            chave.Definir(Convert.FromBase64String(existente.Valor), OrigemChaveAssinatura.BaseDados,
                anterior is null ? null : Convert.FromBase64String(anterior.Valor));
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

/// <summary>
/// Rotação: a actual passa a anterior (continua a validar os tokens já emitidos) e entra uma nova. Com a chave na
/// configuração, roda-se lá (ChaveAssinaturaAnterior = actual, ChaveAssinatura = nova) e reinicia-se.
/// TODO(P13b): com várias instâncias, as outras só lêem as chaves novas ao reiniciar.
/// </summary>
public class RotacaoChaveAssinatura(ChaveAssinaturaJwt chave, ISegredoSistemaRepository segredos, IUnitOfWork unitOfWork,
    ILogger<RotacaoChaveAssinatura> logger)
{
    public async Task<string> RodarAsync(CancellationToken ct)
    {
        var actual = chave.Chave ?? throw new InvalidOperationException("Chave de assinatura ainda não inicializada.");
        if (chave.Origem == OrigemChaveAssinatura.Configuracao)
            throw new Domain.Exceptions.DomainException(
                "A chave vem da configuração: rode-a lá (Autenticacao__ChaveAssinaturaAnterior = actual, Autenticacao__ChaveAssinatura = nova).");
        var nova = ChaveAssinatura.Gerar();
        if (chave.Origem == OrigemChaveAssinatura.BaseDados)
        {
            await segredos.DefinirAsync(ChaveAssinatura.NomeSegredoAnterior, Convert.ToBase64String(actual.Key), ct);
            await segredos.DefinirAsync(ChaveAssinatura.NomeSegredo, Convert.ToBase64String(nova), ct);
            await unitOfWork.SaveChangesAsync(ct);
        }
        chave.Definir(nova, chave.Origem!.Value, actual.Key);
        logger.LogWarning("Chave de assinatura rodada: kid {Kid} (a anterior, {KidAnterior}, continua a validar).", chave.Chave!.KeyId, actual.KeyId);
        return chave.Chave!.KeyId;
    }
}
