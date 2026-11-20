using CadeLabs.Application.Dtos;
using CadeLabs.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace CadeLabs.Api.Controllers;

[ApiController]
[Consumes("application/json")]
[Route("api/v1/agricultores")]
public sealed class AgricultoresController(IAgricultorService servico) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(AgricultorResposta), StatusCodes.Status201Created, "application/json")]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest, "application/problem+json")]
    public async Task<IActionResult> Criar(CriarAgricultorPedido pedido, CancellationToken cancellationToken)
    {
        var agricultor = await servico.CriarAsync(pedido, cancellationToken);
        return CreatedAtRoute("ObterAgricultor", new { id = agricultor.Id }, agricultor);
    }

    [HttpGet("{id:guid}", Name = "ObterAgricultor")]
    [ProducesResponseType(typeof(AgricultorResposta), StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<AgricultorResposta>> Obter(Guid id, CancellationToken cancellationToken)
    {
        var agricultor = await servico.ObterAsync(id, cancellationToken);
        return agricultor is null ? NotFound() : Ok(agricultor);
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<AgricultorResposta>), StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest, "application/problem+json")]
    public async Task<ActionResult<IReadOnlyList<AgricultorResposta>>> Listar(
        CancellationToken cancellationToken,
        [FromQuery(Name = "offset")] int deslocamento = 0,
        [FromQuery(Name = "limit")] int limite = 50) =>
        Ok(await servico.ListarAsync(deslocamento, limite, cancellationToken));

    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(AgricultorResposta), StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<AgricultorResposta>> Actualizar(Guid id, ActualizarAgricultorPedido pedido, CancellationToken cancellationToken)
    {
        var agricultor = await servico.ActualizarAsync(id, pedido, cancellationToken);
        return agricultor is null ? NotFound() : Ok(agricultor);
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> Excluir(Guid id, CancellationToken cancellationToken) =>
        await servico.ExcluirAsync(id, cancellationToken) ? NoContent() : NotFound();
}
