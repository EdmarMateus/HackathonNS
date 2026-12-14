using Microsoft.AspNetCore.Authorization;
using CadeLabs.Api.Seguranca;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace CadeLabs.Api.Controllers;

[Authorize(Policy = Politicas.PodeVerDadosProprios)]
[ApiController]
[Route("api/v1/cotacoes")]
public class CotacoesController(ICotacaoService service) : ControllerBase
{
    /// <summary>Simula a cotação de uma parcela. Não grava nada.</summary>
    [HttpPost]
    public async Task<ActionResult<CotacaoResponse>> Create(CreateCotacaoRequest request, CancellationToken ct) =>
        Ok(await service.CreateAsync(request, ct));
}
