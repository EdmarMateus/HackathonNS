using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace CadeLabs.Api.Controllers;

/// <summary>Serviço de recepção de dados meteorológicos (INAMET, GGPEN ou simulação).</summary>
[ApiController]
[Route("api/v1/eventos")]
public class EventosController(IIngestaoService service) : ControllerBase
{
    /// <summary>Recebe a chuva de um dia numa estação e recalcula as apólices afectadas. Repetir o mesmo dia actualiza a leitura.</summary>
    [HttpPost("chuva")]
    public async Task<ActionResult<IngestaoResponse>> ReceberChuva(ChuvaRecebidaRequest request, CancellationToken ct) =>
        Ok(await service.ReceberChuvaAsync(request, ct));

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<EventoResponse>>> List(int limite = 50, CancellationToken ct = default) =>
        Ok(await service.ListEventosAsync(limite, ct));
}
