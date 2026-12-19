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
    decimal? AreaMedidaHa = null)
{
    /// <summary>Província onde o desenho cai.</summary>
    public Provincia? Provincia { get; init; }
    public string? ProvinciaNome { get; init; }
    public string? Municipio { get; init; }
    /// <summary>Onde se mede a chuva desta parcela; nula enquanto não for marcada.</summary>
    public ReferenciaParcelaResponse? Referencia { get; init; }
    public FonteAguaResponse? FonteAgua { get; init; }
}

/// <param name="Estacao">Estação do INAMET; falso: célula de satélite CHIRPS.</param>
/// <param name="Virtual">Estação virtual: série estimada, não medida.</param>
public record ReferenciaParcelaResponse(string Codigo, string Nome, bool Estacao, bool Virtual, double DistanciaKm, string Motivo);

public record FonteAguaResponse(TipoFonteAgua Tipo, string TipoNome, bool? TodoOAno);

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
