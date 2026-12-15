using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Seguranca;
using CadeLabs.Domain.Enums;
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
            if (await repo.GetByNomeAsync(ChaveAssinatura.NomeSegredo, ct) is null)
            {
                var gerada = ChaveAssinatura.Gerar();
                try
                {
                    await repo.AddAsync(new SegredoSistema { Nome = ChaveAssinatura.NomeSegredo, Valor = Convert.ToBase64String(gerada) }, ct);
                    await scope.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync(ct);
                    chave.Definir(gerada, OrigemChaveAssinatura.BaseDados);
                    logger.LogWarning("Autenticacao:ChaveAssinatura não configurada: gerada uma chave aleatória e guardada na base de dados. " +
                                      "Configure Autenticacao__ChaveAssinatura para a controlar e rodar.");
                    return;
                }
                catch (Microsoft.EntityFrameworkCore.DbUpdateException)
                {
                    // Outra instância arrancou ao mesmo tempo e gravou primeiro (índice único em Nome): vale a dela.
                    logger.LogWarning("Chave de assinatura gravada por outra instância no mesmo arranque: a reler a da base de dados.");
                }
            }
            if (!await RecargaChavesAssinatura.LerAsync(scopes, chave, ct))
                throw new InvalidOperationException("Chave de assinatura não encontrada depois de gravada.");
            logger.LogWarning("Autenticacao:ChaveAssinatura não configurada: a usar a chave guardada na base de dados.");
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Sem BD (ou tabela por migrar) a API arranca na mesma: chave efémera e erro no log.
            chave.Definir(ChaveAssinatura.Gerar(), OrigemChaveAssinatura.Efemera);
            logger.LogError("Não foi possível ler/gravar a chave de assinatura na base de dados ({Tipo}); a usar uma chave efémera.", ex.GetType().Name);
        }
    }

    public Task StopAsync(CancellationToken ct) => Task.CompletedTask;
}

/// <summary>
/// Rotação: a actual passa a anterior (continua a validar os tokens já emitidos) e entra uma nova. Com a chave na
/// configuração, roda-se lá (ChaveAssinaturaAnterior = actual, ChaveAssinatura = nova) e reinicia-se.
/// Com várias instâncias, as outras lêem as chaves novas em <see cref="RecargaChavesAssinatura"/> (Autenticacao:SegundosRecargaChaves).
/// </summary>
public class RotacaoChaveAssinatura(ChaveAssinaturaJwt chave, ISegredoSistemaRepository segredos, IUnitOfWork unitOfWork,
    IAuditoriaSegurancaService seguranca, ILogger<RotacaoChaveAssinatura> logger)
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
        }
        await seguranca.RegistarAsync(TipoEventoSeguranca.ChaveAssinaturaRodada, null, null,
            $"Nova chave {ChaveAssinatura.Kid(nova)}; a anterior ({actual.KeyId}) continua a validar.", ct);
        await unitOfWork.SaveChangesAsync(ct);
        chave.Definir(nova, chave.Origem!.Value, actual.Key);
        logger.LogWarning("Chave de assinatura rodada: kid {Kid} (a anterior, {KidAnterior}, continua a validar).", chave.Chave!.KeyId, actual.KeyId);
        return chave.Chave!.KeyId;
    }
}

/// <summary>
/// Com a chave guardada na BD e várias instâncias: relê as chaves de tempos a tempos (Autenticacao:SegundosRecargaChaves;
/// 0 desliga), para uma rotação feita noutra instância chegar a esta sem reiniciar. Com outra origem não faz nada.
/// </summary>
public class RecargaChavesAssinatura(ChaveAssinaturaJwt chave, OpcoesAutenticacao opcoes, IServiceScopeFactory scopes,
    ILogger<RecargaChavesAssinatura> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (opcoes.SegundosRecargaChaves <= 0) return;
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(opcoes.SegundosRecargaChaves));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            if (chave.Origem != OrigemChaveAssinatura.BaseDados) continue;
            try
            {
                var antes = chave.Chave?.KeyId;
                if (await LerAsync(scopes, chave, stoppingToken) && chave.Chave?.KeyId != antes)
                    logger.LogWarning("Chave de assinatura rodada noutra instância: a usar o kid {Kid}.", chave.Chave?.KeyId);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError("Não foi possível reler as chaves de assinatura ({Tipo}); fica a actual.", ex.GetType().Name);
            }
        }
    }

    /// <summary>Lê a actual e a anterior de segredos_sistema. false se ainda não houver chave guardada.</summary>
    public static async Task<bool> LerAsync(IServiceScopeFactory scopes, ChaveAssinaturaJwt chave, CancellationToken ct)
    {
        using var scope = scopes.CreateScope();
        var repo = scope.ServiceProvider.GetRequiredService<ISegredoSistemaRepository>();
        var actual = await repo.GetByNomeAsync(ChaveAssinatura.NomeSegredo, ct);
        if (actual is null) return false;
        var anterior = await repo.GetByNomeAsync(ChaveAssinatura.NomeSegredoAnterior, ct);
        var bytes = Convert.FromBase64String(actual.Valor);
        var anteriorBytes = anterior is null ? null : Convert.FromBase64String(anterior.Valor);
        if (chave.Chave?.KeyId == ChaveAssinatura.Kid(bytes) && chave.Anterior?.KeyId == (anteriorBytes is null ? null : ChaveAssinatura.Kid(anteriorBytes)))
            return true; // sem mudanças
        chave.Definir(bytes, OrigemChaveAssinatura.BaseDados, anteriorBytes);
        return true;
    }
}
