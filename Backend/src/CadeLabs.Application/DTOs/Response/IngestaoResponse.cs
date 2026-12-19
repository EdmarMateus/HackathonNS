using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Response;

public record IngestaoResponse(
    Guid EventoId,
    bool EventoNovo,
    Guid EstacaoId,
    string EstacaoNome,
    DateOnly Data,
    decimal Milimetros,
    OrigemDados Fonte,
    bool AcumuladoMudou,
    string ExplicacaoSimples,
    IReadOnlyList<ApoliceAvaliadaResponse> ApolicesAvaliadas,
    int NotificacoesChuvaCriadas)
{
    /// <summary>Avisos PARAMETRO_ILUSTRATIVO dos parâmetros que decidem o evento.</summary>
    public IReadOnlyList<string> Avisos { get; init; } = [];
    // Fecho dos dados (D8): campos novos.
    /// <summary>A mesma leitura (mesmo idExterno e valor) já tinha sido recebida: nada mudou.</summary>
    public bool Duplicado { get; init; }
    /// <summary>Horas entre a observação (observadoEm, ou o fim do dia) e a recepção: a frescura do dado.</summary>
    public decimal? AtrasoHoras { get; init; }
    public bool TemperaturaGuardada { get; init; }
    /// <summary>Valor implausível (A.7): guardado, mas não conta até ser confirmado.</summary>
    public bool EmQuarentena { get; init; }
}

public record ApoliceAvaliadaResponse(
    Guid ApoliceId,
    string Numero,
    EstadoApolice Estado,
    AcompanhamentoResponse? Acompanhamento);
