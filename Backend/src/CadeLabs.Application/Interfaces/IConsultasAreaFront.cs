using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.Interfaces;

/// <summary>Leituras novas para o front (fecho da integração): paginadas no servidor.</summary>
public interface IConsultasAreaFront
{
    Task<(IReadOnlyList<TrabalhoSegundoPlano> Itens, int Total)> TrabalhosAsync(TipoTrabalho tipo, int pagina, int tamanho, CancellationToken ct);
    Task<(IReadOnlyList<EventoSinistro> Itens, int Total)> EventosDaApoliceAsync(Guid apoliceId, int pagina, int tamanho, CancellationToken ct);
    Task<IReadOnlyDictionary<Guid, PagamentoIndemnizacao>> PagamentosPorEventoAsync(IReadOnlyCollection<Guid> eventoIds, CancellationToken ct);
    Task<(IReadOnlyList<(PagamentoIndemnizacao Pagamento, string? EventoReferencia)> Itens, int Total)> PagamentosDaApoliceAsync(Guid apoliceId,
        int pagina, int tamanho, CancellationToken ct);
}
