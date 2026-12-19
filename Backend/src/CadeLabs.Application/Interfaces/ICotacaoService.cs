using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Subscricao;
using CadeLabs.Domain.Entities;

namespace CadeLabs.Application.Interfaces;

public interface ICotacaoService
{
    Task<CotacaoResponse> CreateAsync(CreateCotacaoRequest request, CancellationToken ct);
    /// <summary>Igual a CreateAsync, mas devolve também as condições completas (para a proposta).</summary>
    Task<Services.CotacaoInterna> CotarAsync(CreateCotacaoRequest request, CancellationToken ct);
    /// <summary>Volta a verificar todas as condições de A.4 de uma proposta, com os dados de hoje e o preço fixado.</summary>
    Task<IReadOnlyList<CondicaoSubscricao>> ReverAsync(Proposta proposta, bool aceites, bool pago, CancellationToken ct);
}
