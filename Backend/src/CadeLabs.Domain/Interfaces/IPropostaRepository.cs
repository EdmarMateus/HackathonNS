using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Interfaces;

public interface IPropostaRepository
{
    Task<Proposta?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<Proposta>> ListAsync(Guid? agricultorId, CancellationToken ct);
    Task AddAsync(Proposta proposta, CancellationToken ct);
    Task AddAceitacaoAsync(AceitacaoCondicoes aceitacao, CancellationToken ct);
    Task<AceitacaoCondicoes?> GetAceitacaoAsync(Guid propostaId, CancellationToken ct);
    Task<PagamentoPremio?> GetPagamentoAsync(Guid id, CancellationToken ct);
    /// <summary>Pagamento activo (Pendente ou Confirmado) da proposta.</summary>
    Task<PagamentoPremio?> GetPagamentoActivoAsync(Guid propostaId, CancellationToken ct);
    Task AddPagamentoAsync(PagamentoPremio pagamento, CancellationToken ct);
    /// <summary>Há apólice não recusada nem encerrada nesta parcela, campanha e cultura?</summary>
    Task<bool> ExisteApoliceSobrepostaAsync(Guid parcelaId, string campanha, Cultura cultura, CancellationToken ct);
    Task<Apolice?> GetApoliceByPropostaAsync(Guid propostaId, CancellationToken ct);
    /// <summary>Quantas apólices já têm número sequencial NS-{ano}-NNNNNN.</summary>
    Task<int> ContarNumerosSequenciaisAsync(int ano, CancellationToken ct);
    Task AddApoliceAsync(Apolice apolice, CancellationToken ct);
}
