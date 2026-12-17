using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Response;

/// <param name="Milimetros">Chuva acumulada no período, tal como a fonte a publicou. Nulo quando está em falta (nunca zero).</param>
/// <param name="MilimetrosCalibrados">Valor depois da calibração homologada, ao lado do original. Nulo sem calibração.</param>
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
    decimal? MilimetrosCalibrados,
    QualidadeObservacao Qualidade,
    DateTime IngeridaEm,
    string HashOrigem,
    string HashBruto,
    string Explicacao);

/// <param name="HashOrigem">SHA-256 do ficheiro bruto (guardado tal como chegou).</param>
/// <param name="FicheiroNovo">Falso se este ficheiro (mesmo hash) já tinha sido recebido.</param>
/// <param name="Gravadas">Observações novas.</param>
/// <param name="JaExistentes">Iguais a uma já gravada (mesma fonte, versão, local e período): ignoradas.</param>
/// <param name="EmFalta">Das gravadas, quantas sem valor (ficam EmFalta, nunca zero).</param>
/// <param name="Contrato">Contrato em que o ficheiro veio (ex.: "observacao_v1").</param>
/// <param name="LocaisCriados">Locais novos criados a partir do bloco "local" do contrato.</param>
public record IngestaoObservacoesResponse(
    string HashOrigem,
    bool FicheiroNovo,
    int Lidas,
    int Gravadas,
    int JaExistentes,
    int EmFalta,
    string Mensagem,
    string Contrato = "",
    int LocaisCriados = 0)
{
    /// <summary>Observações com outro valor para o mesmo local e período, postas em quarentena (fecho dos dados, D3).</summary>
    public int EmQuarentena { get; init; }
}
