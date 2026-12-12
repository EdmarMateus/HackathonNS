using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace CadeLabs.Api.Controllers;

[ApiController]
[Route("api/v1/notificacoes")]
public class NotificacoesController(INotificacaoService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<NotificacaoResponse>>> List([FromQuery] Guid agricultorId, CancellationToken ct) =>
        Ok(await service.ListAsync(agricultorId, ct));

    [HttpPost("{id:guid}/lida")]
    public async Task<ActionResult<NotificacaoResponse>> MarcarLida(Guid id, CancellationToken ct) =>
        Ok(await service.MarcarLidaAsync(id, ct));
}
