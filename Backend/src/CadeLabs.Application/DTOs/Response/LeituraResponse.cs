using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Response;

public record LeituraResponse(DateOnly Data, decimal Milimetros, OrigemDados Fonte);
