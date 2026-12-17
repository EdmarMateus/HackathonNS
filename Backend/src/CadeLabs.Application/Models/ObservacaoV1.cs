using System.Text.Json.Nodes;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.Models;

/// <summary>Local tal como vem no contrato (tipo, código, coordenadas, altitude).</summary>
public record LocalContrato(TipoLocalObservacao Tipo, string Codigo, double Latitude, double Longitude, double? Altitude);

/// <summary>
/// Observação normalizada, a única forma em que os services vêem chuva. Cada versão do contrato (observacao_v1, e no futuro
/// observacao_v2) converte-se para este modelo, por isso as versões funcionam em paralelo.
/// Período em UTC com início incluído e fim excluído.
/// </summary>
/// <param name="Contrato">Contrato de onde veio (ex.: "observacao_v1").</param>
/// <param name="Milimetros">Chuva acumulada no período, em mm. Nulo = em falta (nunca zero).</param>
/// <param name="Origem">Onde está no ficheiro ("linha 3", "observacoes[2]"), para as mensagens de erro.</param>
public record ObservacaoContrato(
    string Contrato,
    string Fonte,
    string VersaoConjunto,
    LocalContrato Local,
    DateTime InicioUtc,
    DateTime FimUtc,
    Granularidade Granularidade,
    decimal? Milimetros,
    QualidadeObservacao Qualidade,
    string HashBruto,
    string Origem)
{
    /// <summary>Primeiro dia do período.</summary>
    public DateOnly DataInicio => DateOnly.FromDateTime(InicioUtc);
    /// <summary>Último dia do período (incluído), como se guarda em ObservacaoPrecipitacao.</summary>
    public DateOnly DataFim => DateOnly.FromDateTime(FimUtc).AddDays(-1);

    // Campos opcionais do contrato (fecho dos dados, D4): a origem do valor. Nulos nos ficheiros antigos.
    public string? ValorBruto { get; init; }
    public string? UnidadeOriginal { get; init; }
    public string? CodigoFalta { get; init; }
    public string? LinhaOrigem { get; init; }
    /// <summary>"real" (omissão), "simulada" ou "manual".</summary>
    public string? OrigemDados { get; init; }
}

/// <summary>Um documento ainda por validar contra o esquema do contrato, com a sua posição no ficheiro.</summary>
public record DocumentoObservacao(JsonObject Documento, string Origem);

/// <summary>O que um adaptador leu: documentos no contrato indicado e erros de formato por campo ("linha 3: milimetros").</summary>
public record LeituraFonte(string Contrato, IReadOnlyList<DocumentoObservacao> Documentos, IReadOnlyDictionary<string, string[]> Erros);

/// <summary>
/// Pedido a um adaptador. Os adaptadores de ficheiro usam <see cref="Conteudo"/>; os que vão buscar dados usam o local e o período.
/// <see cref="Fonte"/> é nulo quando o ficheiro traz várias fontes (importação genérica).
/// </summary>
public record PedidoLeitura(FonteDados? Fonte, string? Conteudo = null, LocalObservacao? Local = null, DateOnly? Inicio = null, DateOnly? Fim = null);

/// <summary>
/// Opções de uma ingestão. Seco: valida tudo contra as regras e o que já está gravado, mas não escreve nada
/// (o onboarding usa-o para o relatório). LoteImportacaoId: as observações ficam ligadas ao lote (para o reverter).
/// ProvinciaPorLocal: província declarada pela fonte para os locais novos.
/// </summary>
public record OpcoesIngestao(Guid? LoteImportacaoId = null, bool Seco = false,
    IReadOnlyDictionary<string, CadeLabs.Domain.Enums.Provincia>? ProvinciaPorLocal = null)
{
    /// <summary>
    /// Fecho dos dados (D3): o mesmo local e período com outro valor na mesma versão vai para quarentena (ConflitoObservacao) em vez
    /// de recusar o ficheiro inteiro. Usado nos lotes e pacotes; a ingestão directa do contrato continua a recusar.
    /// </summary>
    public bool ConflitosEmQuarentena { get; init; }
}
