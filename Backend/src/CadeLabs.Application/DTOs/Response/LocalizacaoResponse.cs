using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Response;

public record LocalizacaoResponse(
    Provincia Provincia,
    string Municipio,
    string? Comuna,
    string? Referencia,
    double? Latitude,
    double? Longitude,
    double? PrecisaoMetros,
    OrigemCoordenadas? Origem,
    string ProvinciaNome);
