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
    IReadOnlyList<string> Avisos);

/// <param name="Nota">Ex.: "A calibrar com o INAMET" nas regiões sem datas confirmadas.</param>
public record PeriodoResponse(DateOnly Inicio, DateOnly Fim, string Campanha, DateOnly VendaAte, string Nota);

/// <param name="Sugestao">Sempre "sugerido pelo sistema".</param>
public record ReferenciaResponse(string Codigo, string Nome, TipoFonteChuva Tipo, double Latitude, double Longitude, double DistanciaKm, bool Virtual,
    string Motivo, string Sugestao, string FontePrincipal, string Confirmacao, EstadoConfirmacao EstadoConfirmacao);

/// <summary>Indicadores de A.2 e a simulação histórica ("em X de N anos teria recebido algo").</summary>
public record RiscoResponse(decimal PerdaEsperada, decimal DesvioPadrao, decimal Frequencia, int AnosComPagamento, int AnosTotal, int PiorAno,
    decimal PiorAnoMm, decimal PiorAnoTaxa, string Frase, decimal Lambda, string LambdaMotivo, bool SerieCompletada, EstadoLocalizacao Estado,
    string EstadoNome, IReadOnlyDictionary<string, decimal> PercentisMm, IReadOnlyList<AnoRisco> Anos);

public record AlternativaResponse(AlternativaPremio Codigo, string Titulo, string Descricao, decimal Capital, IReadOnlyList<LimiteApolice> Limites,
    decimal PremioComercial, decimal APagar, decimal TaxaComercialPct);
