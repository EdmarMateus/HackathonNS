using CadeLabs.Api.Seguranca;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Interfaces;
using CadeLabs.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CadeLabs.Api.Controllers;

/// <summary>Contas internas (Gestor, Operador, Inspector): política PodeGerirUtilizadores (só Gestor na matriz).</summary>
[Authorize(Policy = Politicas.PodeGerirUtilizadores)]
[ApiController]
[Route("api/v1/utilizadores")]
public class UtilizadoresController(IContaService contas) : ControllerBase
{
    /// <summary>Lista paginada (tamanho até 100), filtros perfil, estado e pesquisa por nome ou email.</summary>
    [HttpGet]
    public async Task<ActionResult<PaginaNumeradaResponse<UtilizadorResponse>>> Listar([FromQuery] PerfilUtilizador? perfil,
        [FromQuery] EstadoUtilizador? estado, [FromQuery] string? pesquisa, [FromQuery] int? pagina, [FromQuery] int? tamanho,
        CancellationToken ct) =>
        Ok(await contas.ListarUtilizadoresAsync(perfil, estado, pesquisa, pagina, tamanho, ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<UtilizadorResponse>> Obter(Guid id, CancellationToken ct) => Ok(await contas.ObterUtilizadorAsync(id, ct));

    [HttpPost]
    public async Task<ActionResult<UtilizadorResponse>> Criar(CriarUtilizadorRequest request, CancellationToken ct) =>
        StatusCode(StatusCodes.Status201Created, await contas.CriarUtilizadorAsync(request, ct));

    /// <summary>Bloquear, desactivar ou reactivar, com motivo.</summary>
    [HttpPut("{id:guid}/estado")]
    public async Task<ActionResult<UtilizadorResponse>> MudarEstado(Guid id, MudarEstadoUtilizadorRequest request, CancellationToken ct) =>
        Ok(await contas.MudarEstadoAsync(id, request, ct));
}
