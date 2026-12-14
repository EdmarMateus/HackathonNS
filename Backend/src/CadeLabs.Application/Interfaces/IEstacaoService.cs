using CadeLabs.Application.DTOs.Response;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.Interfaces;

public interface IEstacaoService
{
    Task<IReadOnlyList<EstacaoResponse>> ListAsync(CancellationToken ct);
    /// <summary>Filtra por província e por tipo ("ESTACAO" ou "CHIRPS_GRADE").</summary>
    Task<IReadOnlyList<EstacaoResponse>> ListAsync(Provincia? provincia, string? tipo, CancellationToken ct);
    /// <summary>Leituras diárias entre <paramref name="de"/> e <paramref name="ate"/> (por omissão, os últimos 60 dias; máximo 366).</summary>
    Task<IReadOnlyList<LeituraResponse>> ListObservacoesAsync(Guid id, DateOnly? de, DateOnly? ate, CancellationToken ct);
    Task<ImportacaoEstacoesResponse> ImportarCsvAsync(string csv, CancellationToken ct);
}
