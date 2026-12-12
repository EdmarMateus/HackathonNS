using CadeLabs.Application.DTOs.Response;
using CadeLabs.Domain.Entities;

namespace CadeLabs.Application.Interfaces;

public interface IMotorParametricoService
{
    /// <summary>
    /// Recalcula as fases ainda abertas da apólice com a chuva gravada, guarda as avaliações, notifica
    /// fases fechadas e, quando todas fecham, encerra a apólice e regista a indemnização. Grava as alterações.
    /// </summary>
    Task<IReadOnlyList<AvaliacaoFaseResponse>> AvaliarApoliceAsync(Apolice apolice, CancellationToken ct);
}
