using CadeLabs.Application.Calculators;
using CadeLabs.Application.Subscricao;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Response;

/// <param name="Elegivel">Todas as condições de A.4 que se podem verificar agora estão cumpridas (falta aceitar e pagar).</param>
/// <param name="MotivosRecusa">O que falha, em palavras do cliente.</param>
/// <param name="Referencia">Escolhida pelo sistema (nula se a parcela não estiver no piloto).</param>
public record CotacaoResponse(
    bool Elegivel,
    IReadOnlyList<string> MotivosRecusa,
    IReadOnlyList<CondicaoSubscricao> Condicoes,
    Guid ParcelaId,
    Cultura Cultura,
    string CulturaNome,
    Guid? ParcelaCulturaId,
    decimal PercentagemArea,
    decimal AreaSeguradaHa,
    AreaResponse AreaSegurada,
    string? Campanha,
    ProdutoResumoResponse? Produto,
    PeriodoResponse? Periodo,
    ReferenciaResponse? Referencia,
    RiscoResponse? Risco,
    decimal? NormalMm,
    IReadOnlyList<LimiteApolice> Limites,
    decimal Capital,
    decimal CapitalPadrao,
    string? CapitalExplicacao,
    DecomposicaoPremio? Premio,
    AlternativaPremio Alternativa,
    IReadOnlyList<AlternativaResponse> Alternativas,
    string AvisoRiscoBase,
    IReadOnlyList<string> Avisos)
{
    /// <summary>Área declarada pelo agricultor e medida no mapa, da parcela toda. O capital usa a menor das duas (A.1).</summary>
    public decimal AreaDeclaradaHa { get; init; }
    public decimal? AreaMedidaHa { get; init; }
    public TerrenoParcela? Terreno { get; init; }
    /// <summary>O que o GGPN diz do evento (A.5). Na simulação ainda não há evento: traz só as últimas leituras.</summary>
    public SinalGgpn? SinalGgpn { get; init; }
    /// <summary>O que baixa (ou não) o valor a pagar nesta parcela, em palavras simples.</summary>
    public IReadOnlyList<SugestaoPremioResponse> ComoPagarMenos { get; init; } = [];
}

/// <param name="APagar">Quanto pagaria; nulo quando a sugestão não muda o preço hoje.</param>
public record SugestaoPremioResponse(string Titulo, string Texto, decimal? APagar);

/// <param name="Nota">Ex.: "A calibrar com o INAMET" nas regiões sem datas confirmadas.</param>
public record PeriodoResponse(DateOnly Inicio, DateOnly Fim, string Campanha, DateOnly VendaAte, string Nota);

/// <param name="Sugestao">Sempre "sugerido pelo sistema".</param>
public record ReferenciaResponse(string Codigo, string Nome, TipoFonteChuva Tipo, double Latitude, double Longitude, double DistanciaKm, bool Virtual,
    string Motivo, string Sugestao, string FontePrincipal, string Confirmacao, EstadoConfirmacao EstadoConfirmacao)
{
    /// <summary>Teste de consistência da perda esperada com o CHIRPS (A.2, passo 6). Não confirma eventos.</summary>
    public string ComparacaoHistorica { get; init; } = string.Empty;
}

/// <summary>Indicadores de A.2 e a simulação histórica ("em X de N anos teria recebido algo").</summary>
public record RiscoResponse(decimal PerdaEsperada, decimal DesvioPadrao, decimal Frequencia, int AnosComPagamento, int AnosTotal, int PiorAno,
    decimal PiorAnoMm, decimal PiorAnoTaxa, string Frase, decimal Lambda, string LambdaMotivo, bool SerieCompletada, EstadoLocalizacao Estado,
    string EstadoNome, IReadOnlyDictionary<string, decimal> PercentisMm, IReadOnlyList<AnoRisco> Anos)
{
    /// <summary>Anos da série sem dados que cheguem: não entram em nenhuma conta.</summary>
    public IReadOnlyList<int> AnosExcluidos { get; init; } = [];
}

/// <param name="TaxaComercialPct">Taxa real: prémio comercial ÷ capital seguro desta alternativa.</param>
public record AlternativaResponse(AlternativaPremio Codigo, string Titulo, string Descricao, decimal Capital, IReadOnlyList<LimiteApolice> Limites,
    decimal PremioComercial, decimal APagar, decimal TaxaComercialPct)
{
    /// <summary>Falso quando a taxa desta alternativa continua acima do máximo: mostra-se, mas não se vende.</summary>
    public bool Vendavel { get; init; } = true;
    /// <summary>Quanto se paga a menos do que nas condições-padrão.</summary>
    public decimal PoupancaAoa { get; init; }
    /// <summary>Em quantos dos anos passados teria pago.</summary>
    public int AnosComPagamento { get; init; }
    /// <summary>O que se perde em troca, com os anos passados.</summary>
    public string EmTroca { get; init; } = string.Empty;
    /// <summary>A alternativa à venda que teria pago em mais anos.</summary>
    public bool Sugerida { get; init; }
}
