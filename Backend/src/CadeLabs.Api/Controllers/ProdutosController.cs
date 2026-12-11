using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace CadeLabs.Api.Controllers;

[ApiController]
[Route("api/v1/produtos")]
public class ProdutosController(IProdutoService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ProdutoResponse>>> List(CancellationToken ct) =>
        Ok(await service.ListAsync(ct));
}
