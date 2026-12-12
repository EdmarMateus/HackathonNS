using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace CadeLabs.Api.Controllers;

[ApiController]
[Route("api/v1/auditoria")]
public class AuditoriaController(IAuditoriaService service) : ControllerBase
{
    /// <param name="entidade">Apolice, Produto, Caso, Indemnizacao, Demo, Missao.</param>
    /// <param name="actor">Parte do nome de quem agiu (sem distinguir maiúsculas).</param>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<RegistoAuditoriaResponse>>> List(
        [FromQuery] string? entidade, [FromQuery] string? actor, [FromQuery] int limit = 100, CancellationToken ct = default) =>
        Ok(await service.ListAsync(entidade, actor, limit, ct));
}
