using CadeLabs.Api.Seguranca;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CadeLabs.Api.Controllers;

/// <summary>Ecrãs agregados para o front (fecho T7): um pedido por ecrã, com as mesmas regras de cada recurso.</summary>
[ApiController]
[Route("api/v1/ecras")]
public class EcrasController(IEcrasService service) : ControllerBase
{
    /// <summary>Apólice, proposta, parcela e fazenda, pagamentos, eventos, resumo da explicação, avisos e proximasAccoes.
    /// O Cliente só a sua (outra → 404) e sem eventos nem indemnizações da carteira.</summary>
    [Authorize(Policy = Politicas.PodeVerDadosProprios)]
    [HttpGet("apolice/{id:guid}")]
    public async Task<ActionResult<EcraApoliceResponse>> Apolice(Guid id, CancellationToken ct) => Ok(await service.ApoliceAsync(id, ct));

    /// <summary>Resumo, indicadores, cobertura, monitorização, eventos em revisão, parâmetros pendentes, missões abertas e avisos.</summary>
    [Authorize(Policy = Politicas.PodeVerCarteira)]
    [HttpGet("painel-gestor")]
    public async Task<ActionResult<EcraPainelGestorResponse>> PainelGestor(CancellationToken ct) => Ok(await service.PainelGestorAsync(ct));
}
