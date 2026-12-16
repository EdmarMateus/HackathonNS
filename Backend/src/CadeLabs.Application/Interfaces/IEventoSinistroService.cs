using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.Interfaces;

/// <summary>Sinistro e indemnização (P6).</summary>
public interface IEventoSinistroService
{
    /// <summary>Gera o evento; se a chave (apólice + janela + versão da regra) já existir, devolve o existente com Duplicado=true.</summary>
    Task<EventoSinistroResponse> GerarAsync(GerarEventoRequest request, CancellationToken ct);
    Task<EventoSinistroResponse> GetAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<EventoSinistroResponse>> ListAsync(Guid? apoliceId, EstadoEventoSinistro? estado, int limit, CancellationToken ct);
    Task<RecalculoEventoResponse> RecalcularAsync(Guid id, CancellationToken ct);
    Task<EventoSinistroResponse> DecidirAsync(Guid id, DecisaoEventoRequest request, CancellationToken ct);
    /// <summary>Ordem de pagamento simulada (só Aprovado). Repetir devolve a mesma. Suspenso nunca tem ordem.</summary>
    Task<EventoSinistroResponse> PagarSimuladoAsync(Guid id, CancellationToken ct);
    /// <summary>Confirmação simulada da ordem: o evento passa a Pago (pagamento recebido). Repetir não muda nada.</summary>
    Task<EventoSinistroResponse> ConfirmarPagamentoSimuladoAsync(Guid id, CancellationToken ct);
    /// <summary>Janelas das apólices activas e eventos pendentes (Avaliacao, Confirmado, EmRevisao, Aprovado por pagar, Suspenso).</summary>
    Task<MonitorizacaoResponse> MonitorizarAsync(CancellationToken ct);
}
