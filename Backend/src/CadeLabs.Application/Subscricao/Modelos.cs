using CadeLabs.Application.Calculators;
using CadeLabs.Application.Interfaces;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Regras;

namespace CadeLabs.Application.Subscricao;

/// <summary>Localização de referência (A.1), escolhida pelo sistema: a estação INAMET mais próxima ou a célula CHIRPS da parcela.</summary>
/// <param name="LocalId">Local de observação da estação; nulo numa célula.</param>
/// <param name="Virtual">Estação virtual: a série é estimada, não medida.</param>
/// <param name="Motivo">Porque foi esta, em texto para mostrar.</param>
public record ReferenciaClima(TipoFonteChuva Tipo, string Codigo, string Nome, Guid? LocalId, Provincia Provincia, double Latitude, double Longitude,
    double DistanciaKm, double? Altitude, bool Virtual, string Motivo)
{
    public bool EhEstacao => Tipo == TipoFonteChuva.Estacao;
}

public enum EstadoConfirmacao
{
    [System.ComponentModel.Description("Confirmada")] Confirmada = 1,
    [System.ComponentModel.Description("Divergente")] Divergente = 2,
    /// <summary>Sem segunda fonte: uma activação vai ao Operador (A.6).</summary>
    [System.ComponentModel.Description("Indisponível")] Indisponivel = 3
}

public record ConfirmacaoRisco(EstadoConfirmacao Estado, string? Fonte, decimal? PerdaEsperada, decimal? DiferencaPct, string Texto);

/// <summary>Resultado de A.2 para uma referência e período. <paramref name="Indicadores"/> é nulo sem dados que cheguem.</summary>
public record ResultadoRisco(ReferenciaClima Referencia, string Periodo, EstadoLocalizacao Estado, IndicadoresRisco? Indicadores,
    decimal Lambda, string LambdaMotivo, bool SerieCompletada, int AnosCompletos, decimal FaltasPct, ConfirmacaoRisco Confirmacao,
    decimal? TaxaComercialPct, string FontePrincipal, string VersaoParametros, string VersaoDados, IReadOnlyList<AcumuladoAno> Serie, string Nota);

/// <summary>Uma condição de A.4. <paramref name="Cumprida"/> nulo: ainda por fazer (aceitar, pagar).</summary>
public record CondicaoSubscricao(string Codigo, string Descricao, bool? Cumprida, string Mensagem);

/// <summary>Alternativa quando a taxa passa o máximo (A.3).</summary>
public enum AlternativaPremio
{
    [System.ComponentModel.Description("Condições-padrão")] Nenhuma = 0,
    /// <summary>Já não se oferece: baixar o capital baixa o valor a pagar, não a taxa. Fica para ler propostas e apólices antigas.</summary>
    [System.ComponentModel.Description("Capital mais baixo (já não se oferece)")] CapitalReduzido = 1,
    /// <summary>Limites de seca mais baixos: paga menos vezes.</summary>
    [System.ComponentModel.Description("Limites de seca mais baixos")] LimitesReduzidos = 2,
    /// <summary>Sem a cobertura de excesso de chuva: PE, σ e prémio recalculados só com a seca.</summary>
    [System.ComponentModel.Description("Cobrir só a seca (sem excesso de chuva)")] SoSeca = 3
}

/// <summary>O que as camadas do GGPN dizem do terreno (A.4): aptidão do solo para a cultura e vigor da vegetação.</summary>
/// <param name="ClasseSolo">Classe que ocupa mais área da parcela; nula fora da camada.</param>
/// <param name="PctApta">% da parcela em solo apto para a cultura (num ponto, 0 ou 100).</param>
/// <param name="Ndvi">Mediana do NDVI anual na parcela; nula onde não há camada (só a Huíla tem).</param>
public record TerrenoParcela(string? ClasseSolo, decimal PctApta, decimal? Ndvi, int? NdviAno);

public record LimiteApolice(TipoEventoIndice Tipo, int Grau, string Nome, decimal LimitePct, decimal LimiteMm, decimal IndemnizacaoPct, decimal ValorAoa);
public record ClienteApolice(Guid AgricultorId, string Nome, string Nif);
public record ParcelaApolice(Guid ParcelaId, string Nome, string Fazenda, Provincia Provincia, double Latitude, double Longitude, string GeoJson,
    decimal AreaDeclaradaHa, decimal? AreaMedidaHa, decimal AreaSeguradaHa, string CelulaCodigo);
public record VersoesApolice(Guid ProdutoId, int ProdutoVersao, string Parametros, string Dados);

/// <summary>Tudo o que a apólice digital contém (A.4). Gravado em JSON na proposta e copiado para a apólice; nunca muda.</summary>
public record CondicoesApolice(ClienteApolice Cliente, ParcelaApolice Parcela, Cultura Cultura, string Campanha, DateOnly PeriodoInicio, DateOnly PeriodoFim,
    ReferenciaClima Referencia, decimal NormalMm, string NormalPeriodo, IReadOnlyList<LimiteApolice> Limites, AlternativaPremio Alternativa,
    decimal Capital, string CapitalExplicacao, DecomposicaoPremio Premio, decimal PerdaEsperada, decimal DesvioPadrao, decimal Frequencia,
    string FontePrincipal, string FonteConfirmacao, EstadoConfirmacao EstadoConfirmacao, IReadOnlyList<string> Contingencia, VersoesApolice Versoes)
{
    /// <summary>Fonte da comparação histórica (A.2, passo 6) e da regra dos 10 pontos (A.6). Nula nas apólices anteriores a esta distinção.</summary>
    public string? FonteComparacao { get; init; }
    public TerrenoParcela? Terreno { get; init; }

    private static readonly System.Text.Json.JsonSerializerOptions Json = new(System.Text.Json.JsonSerializerDefaults.Web);

    public string ToJson() => System.Text.Json.JsonSerializer.Serialize(this, Json);

    /// <summary>Nulo nas apólices anteriores ao Anexo A ("{}").</summary>
    public static CondicoesApolice? Ler(string? json) =>
        string.IsNullOrWhiteSpace(json) || json.Trim() == "{}" ? null : System.Text.Json.JsonSerializer.Deserialize<CondicoesApolice>(json, Json);

    /// <summary>A tabela de A.5 desta apólice (pode ter os limites de seca reduzidos).</summary>
    public TabelaIndice Tabela() => new(Limites.Select(l => new NivelIndice(l.Tipo, l.Grau, l.LimitePct, l.IndemnizacaoPct)).ToList());

    public static IReadOnlyList<LimiteApolice> LimitesDe(TabelaIndice tabela, decimal normalMm, decimal capital) =>
        tabela.Seca.Concat(tabela.Excesso).Select(n => new LimiteApolice(n.Tipo, n.Grau, n.Nome, n.LimitePct, Arredondamento.Mm(n.LimiteMm(normalMm)),
            n.IndemnizacaoPct, Arredondamento.Aoa(capital * n.IndemnizacaoPct / 100m))).ToList();
}
