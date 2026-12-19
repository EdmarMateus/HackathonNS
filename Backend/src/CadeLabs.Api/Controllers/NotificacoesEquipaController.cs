using CadeLabs.Api.Seguranca;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CadeLabs.Api.Controllers;

/// <summary>Avisos à equipa da NOSSA (Gestor e Operador): propostas confirmadas pelos agricultores, à espera de vistoria.</summary>
[Authorize(Policy = Politicas.PodeGerirMissoes)]
[ApiController]
[Route("api/v1/notificacoes-equipa")]
public class NotificacoesEquipaController(IVistoriaPropostaService service) : ControllerBase
{
    /// <summary>As 50 mais recentes; porLer=true só as que ninguém leu.</summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<NotificacaoEquipaResponse>>> List([FromQuery] bool porLer, CancellationToken ct) =>
        Ok(await service.NotificacoesAsync(porLer, ct));

    /// <summary>Marca como lida para toda a equipa.</summary>
    [HttpPost("{id:guid}/lida")]
    public async Task<ActionResult<NotificacaoEquipaResponse>> MarcarLida(Guid id, CancellationToken ct) => Ok(await service.MarcarLidaAsync(id, ct));
}
