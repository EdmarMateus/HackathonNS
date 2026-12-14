using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Response;

/// <param name="Milimetros">Chuva acumulada no período. Nulo quando está em falta (nunca zero).</param>
/// <param name="Explicacao">Versão em texto simples para o cliente.</param>
public record ObservacaoPrecipitacaoResponse(
    Guid Id,
    string FonteCodigo,
    string FonteNome,
    string Versao,
    EstadoVersao EstadoVersao,
    string LocalCodigo,
    DateOnly Inicio,
    DateOnly Fim,
    Granularidade Granularidade,
    decimal? Milimetros,
    QualidadeObservacao Qualidade,
    DateTime IngeridaEm,
    string HashOrigem,
    string Explicacao);

/// <param name="HashOrigem">SHA-256 do ficheiro bruto (guardado tal como chegou).</param>
/// <param name="FicheiroNovo">Falso se este ficheiro (mesmo hash) já tinha sido recebido.</param>
/// <param name="Gravadas">Observações novas.</param>
/// <param name="JaExistentes">Iguais a uma já gravada (mesma fonte, versão, local e período): ignoradas.</param>
/// <param name="EmFalta">Das gravadas, quantas sem valor (ficam EmFalta, nunca zero).</param>
public record IngestaoObservacoesResponse(
    string HashOrigem,
    bool FicheiroNovo,
    int Lidas,
    int Gravadas,
    int JaExistentes,
    int EmFalta,
    string Mensagem);
