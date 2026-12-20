using System.Text.Json;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Response;

/// <summary>Estado de uma província no resumo.</summary>
public record ProvinciaCoberturaResponse(
    string Codigo,
    string Nome,
    EstadoCobertura Estado,
    string EstadoDescricao,
    string CorToken,
    bool Vendavel,
    IReadOnlyList<string> Alertas);

/// <summary>GET /cobertura/resumo: províncias por estado. PorEstado tem sempre os quatro estados (zero incluído).</summary>
public record CoberturaResumoResponse(
    EstadoCobertura MinimoParaVender,
    IReadOnlyDictionary<string, int> PorEstado,
    IReadOnlyList<ProvinciaCoberturaResponse> Provincias,
    DateTime CalculadoEm);

/// <summary>Uma estação no detalhe da zona. DentroDoPoligono é nulo quando a zona não tem polígono (não se verifica).</summary>
public record EstacaoZonaResponse(
    Guid Id,
    string Codigo,
    double Latitude,
    double Longitude,
    EstadoLocalObservacao Estado,
    DateOnly? PrimeiraData,
    DateOnly? UltimaData,
    decimal AnosDeSerie,
    decimal CompletudePct,
    decimal SuspeitosPct,
    bool Conta,
    IReadOnlyList<string> Motivos,
    bool? DentroDoPoligono);

/// <summary>Mínimos em uso (ParametroActuarial, Provisórios).</summary>
public record MinimosCoberturaResponse(decimal AnosSerieMin, decimal CompletudeMinPct, decimal RaioEstacaoKm, decimal SuspeitosMaxPct,
    EstadoCobertura MinimoParaVender, bool AceitaSoGrelha = false);

/// <summary>Um recurso que falta para a zona subir de estado e o endpoint de importação/acção que o resolve.</summary>
public record RecursoEmFaltaResponse(string Codigo, string Descricao, string? Metodo, string? Endpoint, EstadoCobertura Desbloqueia);

/// <summary>GET /cobertura/zonas/{codigo}: detalhe, estações, porquê este estado e o que falta para subir.</summary>
public record ZonaCoberturaResponse(
    string Codigo,
    string Nome,
    NivelZona Nivel,
    EstadoCobertura Estado,
    string EstadoDescricao,
    string CorToken,
    bool Vendavel,
    IReadOnlyList<string> Porque,
    IReadOnlyList<string> OQueFaltaParaSubir,
    IReadOnlyList<string> Alertas,
    IReadOnlyList<string> Avisos,
    IReadOnlyList<EstacaoZonaResponse> Estacoes,
    int CelulasGrelha,
    double CentroideLatitude,
    double CentroideLongitude,
    string CentroideOrigem,
    bool TemPoligono,
    bool LimiteAnterior2024,
    string? FonteLimites,
    string? Licenca,
    MinimosCoberturaResponse Minimos,
    IReadOnlyList<RecursoEmFaltaResponse>? RecursosEmFalta = null);

/// <summary>Uma Feature do mapa (GeoJSON). Geometry é Polygon/MultiPolygon, ou Point do centroide quando não há polígono.</summary>
public record FeatureCoberturaResponse(string Type, JsonElement Geometry, IReadOnlyDictionary<string, object?> Properties);

/// <summary>GET /cobertura/mapa: FeatureCollection com a atribuição dos limites no topo.</summary>
public record MapaCoberturaResponse(string Type, string Atribuicao, IReadOnlyList<FeatureCoberturaResponse> Features);
