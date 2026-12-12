namespace CadeLabs.Application.DTOs.Response;

public record DemoAvancarResponse(
    string Cenario,
    int DiaAtual,
    int DiasNaFase,
    IReadOnlyList<LeituraEnviadaResponse> LeiturasEnviadas,
    AcompanhamentoResponse Acompanhamento);

public record LeituraEnviadaResponse(int Dia, DateOnly Data, decimal Milimetros, bool EventoNovo);
