using CadeLabs.Application.Subscricao;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Response;

/// <summary>Risco de uma localização (A.2) nas condições-padrão.</summary>
public record RiscoLocalizacaoResponse(string Codigo, string Nome, TipoFonteChuva Tipo, Provincia Provincia, string ProvinciaNome, double Latitude, double Longitude,
    bool Virtual, EstadoLocalizacao Estado, string EstadoNome, decimal? PerdaEsperada, decimal? DesvioPadrao, decimal? Frequencia, int Anos, int? PiorAno,
    decimal? NormalMm, decimal? TaxaComercialPct, decimal Lambda, EstadoConfirmacao Confirmacao, string ConfirmacaoTexto, string Nota);

public record RiscoLocalizacoesResponse(Cultura Cultura, decimal TaxaMaximaPct, IReadOnlyList<RiscoLocalizacaoResponse> Localizacoes);

public record AcumulacaoLinhaResponse(string Codigo, string Nome, decimal Capital, int Contratos, decimal Limite, decimal UsoPct);

/// <summary>Capital segurado por célula e por província na próxima cobertura à venda de cada região (A.4).</summary>
public record AcumulacaoResponse(IReadOnlyList<AcumulacaoLinhaResponse> Celulas, IReadOnlyList<AcumulacaoLinhaResponse> Regioes);
