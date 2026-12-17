using CadeLabs.Application.Configuracao;
using CadeLabs.Application.Interfaces;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;

namespace CadeLabs.Application.Services;

public record ResultadoGuardado(int StatusCode, string? Corpo, string? TipoConteudo);

/// <summary>
/// Idempotency-Key (A6, B5). A mesma chave com o mesmo corpo devolve o resultado guardado; com outro corpo dá 409 IDEMPOTENCY_CONFLICT.
/// O âmbito junta método, caminho e actor (a chave de um utilizador nunca serve outro). Guardadas OpcoesCampo.IdempotenciaDias (7).
/// </summary>
public interface IIdempotenciaService
{
    public const string Conflito = "IDEMPOTENCY_CONFLICT";
    public const string ChaveInvalida = "IDEMPOTENCY_KEY_INVALIDA";

    /// <summary>null: chave nova. Lança 409 se a chave já foi usada com outro corpo.</summary>
    Task<ResultadoGuardado?> ProcurarAsync(string ambito, string chave, string hashCorpo, CancellationToken ct);
    Task GuardarAsync(string ambito, string chave, string hashCorpo, ResultadoGuardado resultado, CancellationToken ct);
    Task<(int Total, int Concluidas, DateTime? Ultima)> ResumoAsync(CancellationToken ct);
}

public class IdempotenciaService(IChaveIdempotenciaRepository repository, IUnitOfWork unitOfWork, IActorContext actor, IClock clock,
    OpcoesCampo? opcoes = null) : IIdempotenciaService
{
    public static void ValidarChave(string chave)
    {
        if (chave.Length is < 8 or > 200 || !chave.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_' or ':' or '.'))
            throw new ValidacaoException(IIdempotenciaService.ChaveInvalida, "Idempotency-Key",
                "A Idempotency-Key tem de ter 8 a 200 caracteres (letras, dígitos, - _ : .), por exemplo um UUID.");
    }

    public async Task<ResultadoGuardado?> ProcurarAsync(string ambito, string chave, string hashCorpo, CancellationToken ct)
    {
        var c = await repository.GetAsync(ambito, chave, ct);
        if (c is null || c.ExpiraEm < clock.AgoraUtc) return null;
        if (c.HashCorpo != hashCorpo)
            throw new ConflitoException(IIdempotenciaService.Conflito, "Esta Idempotency-Key já foi usada com outro pedido. Use uma chave nova.");
        return c.Concluida ? new ResultadoGuardado(c.StatusCode, c.CorpoResposta, c.TipoConteudo) : null;
    }

    public async Task GuardarAsync(string ambito, string chave, string hashCorpo, ResultadoGuardado resultado, CancellationToken ct)
    {
        await repository.RemoverExpiradasAsync(clock.AgoraUtc, ct);
        if (await repository.GetAsync(ambito, chave, ct) is not null) { await unitOfWork.SaveChangesAsync(ct); return; }
        await repository.AddAsync(new ChaveIdempotencia
        {
            Ambito = ambito, Chave = chave, HashCorpo = hashCorpo, Concluida = true, StatusCode = resultado.StatusCode,
            CorpoResposta = resultado.Corpo, TipoConteudo = resultado.TipoConteudo, ActorSub = actor.Sub,
            CreatedAt = clock.AgoraUtc, ExpiraEm = clock.AgoraUtc.AddDays(opcoes?.IdempotenciaDias ?? 7)
        }, ct);
        try { await unitOfWork.SaveChangesAsync(ct); }
        catch (ChaveDuplicadaException) { /* outra instância guardou a mesma chave ao mesmo tempo: fica a dela */ }
    }

    public async Task<(int Total, int Concluidas, DateTime? Ultima)> ResumoAsync(CancellationToken ct) =>
        actor.Sub is { } sub ? await repository.ResumoActorAsync(sub, ct) : (0, 0, null);
}
