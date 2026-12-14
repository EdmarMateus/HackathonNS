using Microsoft.AspNetCore.Authorization;
using CadeLabs.Api.Seguranca;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace CadeLabs.Api.Controllers;

[Authorize(Policy = Politicas.PodeVerDadosProprios)]
[ApiController]
[Route("api/v1/notificacoes")]
public class NotificacoesController(INotificacaoService service) : ControllerBase
{
    /// <param name="agricultorId">Obrigatório.</param>
    /// <param name="desde">Opcional (ISO 8601): só notificações criadas a partir deste instante.</param>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<NotificacaoResponse>>> List(
        [FromQuery] Guid agricultorId, [FromQuery] DateTime? desde, CancellationToken ct) =>
        Ok(await service.ListAsync(agricultorId, desde, ct));

    [HttpPost("{id:guid}/lida")]
    public async Task<ActionResult<NotificacaoResponse>> MarcarLida(Guid id, CancellationToken ct) =>
        Ok(await service.MarcarLidaAsync(id, ct));
}
