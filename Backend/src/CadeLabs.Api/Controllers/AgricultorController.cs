using CadeLabs.Application.Dtos.Requests;
using CadeLabs.Application.Dtos.Responses;
using CadeLabs.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace CadeLabs.Api.Controllers;

[ApiController]
[Consumes("application/json")]
[Route("api/v1/agricultores")]
public sealed class AgricultorController(IAgricultorService servico) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Criar(CriarAgricultorPedido pedido, CancellationToken cancellationToken)
    {
        var agricultor = await servico.CriarAsync(pedido, cancellationToken);
        return CreatedAtRoute("ObterAgricultor", new { id = agricultor.Id }, agricultor);
    }

    [HttpGet("{id:guid}", Name = "ObterAgricultor")]
    public async Task<ActionResult<AgricultorResposta>> Obter(Guid id, CancellationToken cancellationToken)
    {
        var agricultor = await servico.ObterAsync(id, cancellationToken);
        return agricultor is null ? NotFound() : Ok(agricultor);
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<AgricultorResposta>>> Listar(
        CancellationToken cancellationToken,
        [FromQuery(Name = "offset")] int deslocamento = 0,
        [FromQuery(Name = "limit")] int limite = 50) =>
        Ok(await servico.ListarAsync(deslocamento, limite, cancellationToken));

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<AgricultorResposta>> Actualizar(Guid id, ActualizarAgricultorPedido pedido, CancellationToken cancellationToken)
    {
        var agricultor = await servico.ActualizarAsync(id, pedido, cancellationToken);
        return agricultor is null ? NotFound() : Ok(agricultor);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Excluir(Guid id, CancellationToken cancellationToken) =>
        await servico.ExcluirAsync(id, cancellationToken) ? NoContent() : NotFound();
}
