namespace CadeLabs.Application.DTOs.Response;

public record DemoCenarioResponse(
    string Cenario,
    string Descricao,
    string ProximoPasso,
    Guid AgricultorId,
    Guid FazendaId,
    Guid ParcelaId,
    ApoliceResponse Apolice,
    AcompanhamentoResponse? Acompanhamento);
