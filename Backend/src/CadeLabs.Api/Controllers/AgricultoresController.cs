using CadeLabs.Application.Dtos;
using CadeLabs.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace CadeLabs.Api.Controllers;

[ApiController]
[Route("api/v1/farmers")]
public sealed class AgricultoresController(IAgricultorService servico) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(AgricultorResposta), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<AgricultorResposta>> Criar(CriarAgricultorPedido pedido, CancellationToken cancellationToken)
    {
        var agricultor = await servico.CriarAsync(pedido, cancellationToken);
        return Created($"{Request.Path}/{agricultor.Id}", agricultor);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(AgricultorResposta), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AgricultorResposta>> Obter(Guid id, CancellationToken cancellationToken)
    {
        var agricultor = await servico.ObterAsync(id, cancellationToken);
        return agricultor is null ? NotFound() : Ok(agricultor);
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<AgricultorResposta>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<AgricultorResposta>>> Listar(
        CancellationToken cancellationToken,
        [FromQuery(Name = "offset")] int deslocamento = 0,
        [FromQuery(Name = "limit")] int limite = 50) =>
        Ok(await servico.ListarAsync(deslocamento, limite, cancellationToken));
}
