using CadeLabs.Api.Seguranca;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CadeLabs.Api.Controllers;

/// <summary>Contas internas (Gestor, Operador, Inspector): só o Gestor (política PodeConfigurar, já só Gestor na matriz).</summary>
[Authorize(Policy = Politicas.PodeConfigurar)]
[ApiController]
[Route("api/v1/utilizadores")]
public class UtilizadoresController(IContaService contas) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<UtilizadorResponse>> Criar(CriarUtilizadorRequest request, CancellationToken ct) =>
        StatusCode(StatusCodes.Status201Created, await contas.CriarUtilizadorAsync(request, ct));

    /// <summary>Bloquear, desactivar ou reactivar, com motivo.</summary>
    [HttpPut("{id:guid}/estado")]
    public async Task<ActionResult<UtilizadorResponse>> MudarEstado(Guid id, MudarEstadoUtilizadorRequest request, CancellationToken ct) =>
        Ok(await contas.MudarEstadoAsync(id, request, ct));
}
