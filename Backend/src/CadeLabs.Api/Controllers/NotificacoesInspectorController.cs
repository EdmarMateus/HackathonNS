using CadeLabs.Api.Seguranca;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CadeLabs.Api.Controllers;

/// <summary>Avisos do Inspector autenticado (só os seus): missões, respostas às visitas e revisões dos relatórios.</summary>
[Authorize(Policy = Politicas.PodeExecutarMissoes)]
[ApiController]
[Route("api/v1/notificacoes-inspector")]
public class NotificacoesInspectorController(IAvisosInspectorService service) : ControllerBase
{
    /// <summary>As 50 mais recentes; porLer=true só as por ler.</summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<NotificacaoEquipaResponse>>> List([FromQuery] bool porLer, CancellationToken ct) =>
        Ok(await service.ListarAsync(porLer, ct));

    [HttpPost("{id:guid}/lida")]
    public async Task<ActionResult<NotificacaoEquipaResponse>> MarcarLida(Guid id, CancellationToken ct) => Ok(await service.MarcarLidaAsync(id, ct));
}
