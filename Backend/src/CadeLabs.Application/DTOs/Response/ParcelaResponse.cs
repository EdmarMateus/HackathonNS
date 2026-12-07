using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Response;

public record ParcelaResponse(
    Guid Id,
    Guid FazendaId,
    string Nome,
    Cultura Cultura,
    string CulturaNome,
    decimal AreaHectares);
