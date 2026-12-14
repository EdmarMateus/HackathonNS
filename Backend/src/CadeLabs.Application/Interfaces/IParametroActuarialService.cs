using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;

namespace CadeLabs.Application.Interfaces;

public interface IParametroActuarialService
{
    Task<IReadOnlyList<ParametroActuarialResponse>> ListAsync(CancellationToken ct);
    Task<ParametroActuarialResponse> GetAsync(string codigo, CancellationToken ct);
    /// <summary>Altera um parâmetro: sobe a versão e regista antes, depois e motivo na auditoria.</summary>
    Task<ParametroActuarialResponse> AlterarAsync(string codigo, AlterarParametroRequest request, CancellationToken ct);
}
