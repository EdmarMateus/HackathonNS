namespace CadeLabs.Application.DTOs.Response;

public record PainelResumoResponse(
    IReadOnlyDictionary<string, int> ApolicesPorEstado,
    int TotalApolices,
    IReadOnlyList<EventoResponse> UltimosEventos,
    IReadOnlyList<DecisaoResumoResponse> UltimasDecisoes,
    decimal TotalCalculado,
    decimal TotalPagoSimulado)
{
    // A2: campos novos (opcionais; nulos só se o cliente pedir o resumo antigo por outra via).
    public TotalVariacaoResponse? Agricultores { get; init; }
    public FazendasPainelResponse? Fazendas { get; init; }
    public ApolicesActivasPainelResponse? ApolicesActivas { get; init; }
    public PremiosPainelResponse? Premios { get; init; }
    public IndemnizacoesPainelResponse? Indemnizacoes { get; init; }
    public PedidosPendentesPainelResponse? PedidosPendentes { get; init; }
    public FiltrosPainelResponse? Filtros { get; init; }
    public DateTime? GeradoEm { get; init; }
}

public record DecisaoResumoResponse(
    Guid ApoliceId,
    string NumeroApolice,
    string Estado,
    decimal Valor,
    string Explicacao,
    DateTime CalculadaEm);
