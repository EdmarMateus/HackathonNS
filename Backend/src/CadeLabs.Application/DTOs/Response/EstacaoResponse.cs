using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Response;

public record EstacaoResponse(
    Guid Id,
    string Nome,
    Provincia Provincia,
    string ProvinciaNome,
    double Latitude,
    double Longitude,
    FonteDados Fonte);
