using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Interfaces;

public interface IPagamentoIndemnizacaoRepository
{
    Task<PagamentoIndemnizacao?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<PagamentoIndemnizacao?> GetByEventoAsync(Guid eventoSinistroId, CancellationToken ct);
    Task AddAsync(PagamentoIndemnizacao pagamento, CancellationToken ct);
}

public interface IAnexoRepository
{
    Task AddAsync(Anexo anexo, CancellationToken ct);
    /// <summary>Metadados sem os bytes (Conteudo vazio), mais antigos primeiro.</summary>
    Task<IReadOnlyList<Anexo>> ListAsync(DonoAnexo dono, Guid donoId, CancellationToken ct);
    /// <summary>Com os bytes.</summary>
    Task<Anexo?> GetAsync(DonoAnexo dono, Guid donoId, Guid id, CancellationToken ct);
    Task<int> ContarAsync(DonoAnexo dono, Guid donoId, CancellationToken ct);
    Task<Anexo?> GetPorShaAsync(DonoAnexo dono, Guid donoId, string sha256, CancellationToken ct);
    void Remover(Anexo anexo);
}

public interface IRelatorioMissaoRepository
{
    Task<RelatorioMissaoVersao?> RascunhoAsync(Guid missaoId, CancellationToken ct);
    /// <summary>Versões enviadas (1, 2, …), mais antiga primeiro.</summary>
    Task<IReadOnlyList<RelatorioMissaoVersao>> VersoesAsync(Guid missaoId, CancellationToken ct);
    Task AddAsync(RelatorioMissaoVersao versao, CancellationToken ct);
    Task<IReadOnlyList<ComplementoMissao>> ComplementosAsync(Guid missaoId, CancellationToken ct);
    Task AddComplementoAsync(ComplementoMissao complemento, CancellationToken ct);
}

public interface IChaveIdempotenciaRepository
{
    Task<ChaveIdempotencia?> GetAsync(string ambito, string chave, CancellationToken ct);
    Task AddAsync(ChaveIdempotencia chave, CancellationToken ct);
    Task<int> RemoverExpiradasAsync(DateTime agoraUtc, CancellationToken ct);
    Task<(int Total, int Concluidas, DateTime? Ultima)> ResumoActorAsync(string actorSub, CancellationToken ct);
}
