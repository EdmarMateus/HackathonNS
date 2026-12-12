namespace CadeLabs.Application.DTOs.Response;

public record DemoAvancarResponse(
    string Cenario,
    int Bloco,
    int TotalBlocos,
    int DiaAtual,
    int DiasNaFase,
    string Mensagem,
    IReadOnlyList<LeituraEnviadaResponse> LeiturasEnviadas,
    ExplicacaoResponse Explicacao);

public record LeituraEnviadaResponse(int Dia, DateOnly Data, decimal Milimetros, bool EventoNovo, bool AcumuladoMudou);
