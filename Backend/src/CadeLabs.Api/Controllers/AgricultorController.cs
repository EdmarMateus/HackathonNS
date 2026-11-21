using CadeLabs.Application.Dtos.Requests;
using CadeLabs.Application.Dtos.Responses;
using CadeLabs.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using CadeLabs.Api.Infrastructure;

namespace CadeLabs.Api.Controllers;

[ApiController]
[Consumes("application/json")]
[Route("api/v1/agricultores")]
[Authorize(Roles = "Gestor")]
public sealed class AgricultorController(IAgricultorService servico) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Criar(CriarAgricultorPedido pedido, CancellationToken cancellationToken)
    {
        var agricultor = await servico.CriarAsync(pedido, cancellationToken);
        var db = HttpContext.RequestServices.GetRequiredService<CadeLabs.Infrastructure.Data.AppDbContext>();
        Auditar.Registar(db, User, HttpContext, "AgricultorCriado", "Agricultor", agricultor.Id);
        await db.SaveChangesAsync(cancellationToken);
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
        if (agricultor is not null)
        {
            var db = HttpContext.RequestServices.GetRequiredService<CadeLabs.Infrastructure.Data.AppDbContext>();
            Auditar.Registar(db, User, HttpContext, "AgricultorActualizado", "Agricultor", id);
            await db.SaveChangesAsync(cancellationToken);
        }
        return agricultor is null ? NotFound() : Ok(agricultor);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Excluir(Guid id, CancellationToken cancellationToken)
    {
        if (!await servico.ExcluirAsync(id, cancellationToken)) return NotFound();
        var db = HttpContext.RequestServices.GetRequiredService<CadeLabs.Infrastructure.Data.AppDbContext>();
        Auditar.Registar(db, User, HttpContext, "AgricultorEliminado", "Agricultor", id);
        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }
}
