using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Response;

/// <param name="Cultura">Cultura principal (campo antigo).</param>
/// <param name="GeometriaGeoJson">Ponto ou polígono marcado no mapa; nulo se ainda não foi marcado.</param>
/// <param name="AreaMedidaHa">Área do polígono; nula num ponto.</param>
/// <param name="Culturas">Culturas da campanha actual (consórcio), da maior para a menor percentagem.</param>
public record ParcelaResponse(
    Guid Id,
    Guid FazendaId,
    string Nome,
    Cultura Cultura,
    string CulturaNome,
    decimal AreaHectares,
    decimal AreaHa,
    AreaResponse AreaOriginal,
    string Campanha,
    IReadOnlyList<ParcelaCulturaResponse> Culturas,
    decimal PercentagemLivre,
    string? GeometriaGeoJson = null,
    double? Latitude = null,
    double? Longitude = null,
    decimal? AreaMedidaHa = null);

/// <param name="TemApolice">Já tem apólice (não recusada): não pode ser retirada da parcela.</param>
public record ParcelaCulturaResponse(
    Guid Id,
    Cultura Cultura,
    string CulturaNome,
    string Campanha,
    decimal PercentagemArea,
    decimal AreaHa,
    AreaResponse AreaOriginal,
    bool TemApolice);
