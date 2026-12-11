using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace CadeLabs.Api.Controllers;

[ApiController]
[Route("api/v1/estacoes")]
public class EstacoesController(IEstacaoService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<EstacaoResponse>>> List(CancellationToken ct) =>
        Ok(await service.ListAsync(ct));
}
