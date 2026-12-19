using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Response;

/// <summary>Janela de observação de uma apólice activa: por abrir, aberta ou fechada, e se já tem evento gerado.</summary>
public record JanelaMonitorizadaResponse(Guid ApoliceId, string Numero, DateOnly JanelaInicio, DateOnly JanelaFim, string EstadoJanela,
    int DiasParaFechar, bool TemEvento);

public record MonitorizacaoResponse(
    DateOnly Hoje,
    IReadOnlyList<JanelaMonitorizadaResponse> Janelas,
    IReadOnlyDictionary<EstadoEventoSinistro, int> PendentesPorEstado,
    IReadOnlyList<EventoSinistroResponse> Pendentes);

/// <summary>Resultado de um cenário de demonstração do fluxo novo (proposta → apólice → evento).</summary>
public record DemoFluxoResponse(string Cenario, PropostaResponse Proposta, ApoliceResponse Apolice, EventoSinistroResponse Evento, string Mensagem)
{
    /// <summary>Todos os eventos do cenário, por ordem (o excesso que sobe de nível tem dois).</summary>
    public IReadOnlyList<EventoSinistroResponse> Eventos { get; init; } = [];
}
