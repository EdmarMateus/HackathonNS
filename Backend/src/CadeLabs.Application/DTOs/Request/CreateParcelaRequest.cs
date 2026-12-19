using System.Text.Json;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Request;

/// <param name="Cultura">Cultura principal (campo antigo). Sem <paramref name="Culturas"/>, fica 100% desta cultura.</param>
/// <param name="AreaHectares">Campo antigo (hectares). Use <paramref name="Area"/> para outras unidades.</param>
/// <param name="Culturas">Consórcio: culturas e percentagem da área na campanha.</param>
/// <param name="Campanha">"2026/2027". Por omissão, a campanha de hoje.</param>
/// <param name="Geometria">Desenho no mapa (GeoJSON Point ou Polygon). Tem de ficar dentro das províncias do piloto.</param>
/// <param name="Municipio">Município da parcela; por omissão, o da fazenda se for da mesma província.</param>
public record CreateParcelaRequest(
    Guid FazendaId,
    string Nome,
    Cultura? Cultura,
    decimal? AreaHectares,
    AreaRequest? Area = null,
    IReadOnlyList<CulturaParcelaRequest>? Culturas = null,
    string? Campanha = null,
    JsonElement? Geometria = null,
    string? Municipio = null,
    FonteAguaRequest? FonteAgua = null);

public record UpdateParcelaRequest(string? Nome, decimal? AreaHectares, AreaRequest? Area = null,
    JsonElement? Geometria = null, string? Municipio = null, FonteAguaRequest? FonteAgua = null);

/// <summary>Fonte de água da parcela (informativa).</summary>
/// <param name="TodoOAno">Se dura todo o ano; não se aplica a "só chuva".</param>
public record FonteAguaRequest(TipoFonteAgua Tipo, bool? TodoOAno = null);

public record CulturaParcelaRequest(Cultura Cultura, decimal PercentagemArea);

/// <summary>Substitui as culturas da parcela nesta campanha.</summary>
public record DefinirCulturasRequest(string? Campanha, IReadOnlyList<CulturaParcelaRequest>? Culturas);
