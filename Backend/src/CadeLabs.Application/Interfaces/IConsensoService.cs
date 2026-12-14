using CadeLabs.Application.DTOs.Response;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.Interfaces;

/// <summary>
/// Valor de chuva usado nas decisões, por pêntada, segundo os papéis das fontes na província.
/// Fontes em Sombra são comparadas mas nunca alteram o valor.
/// </summary>
public interface IConsensoService
{
    Task<ConsensoResponse> CalcularAsync(Provincia provincia, Guid localId, DateOnly inicio, DateOnly fim, CancellationToken ct);
}
