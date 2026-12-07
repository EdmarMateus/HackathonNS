using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Request;

public record LocalizacaoRequest(
    Provincia Provincia,
    string Municipio,
    string? Comuna,
    string? Referencia,
    double? Latitude,
    double? Longitude,
    double? PrecisaoMetros,
    OrigemCoordenadas? Origem);
