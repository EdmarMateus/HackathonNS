using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;

namespace CadeLabs.Application.Interfaces;

/// <summary>Subscrição (P4): proposta → aceitação → pagamento do prémio → emissão da apólice.</summary>
public interface IPropostaService
{
    Task<PropostaResponse> CreateAsync(CreatePropostaRequest request, CancellationToken ct);
    Task<PropostaResponse> GetAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<PropostaResponse>> ListAsync(CancellationToken ct);
    Task<PropostaResponse> AceitarAsync(Guid id, AceitarPropostaRequest request, CancellationToken ct);
    /// <summary>Pede o pagamento do prémio. Repetir devolve o mesmo pagamento (não cria outro).</summary>
    Task<PagamentoPremioResponse> PedirPagamentoAsync(Guid id, CancellationToken ct);
    /// <summary>Confirmação simulada (só Development e Staging). Repetir não muda nada.</summary>
    Task<PagamentoPremioResponse> SimularConfirmacaoAsync(Guid pagamentoId, CancellationToken ct);
    /// <summary>Emite a apólice. Só com o prémio Confirmado; uma segunda emissão dá PROPOSTA_JA_EMITIDA (409).</summary>
    Task<ApoliceResponse> EmitirAsync(Guid id, CancellationToken ct);
}
