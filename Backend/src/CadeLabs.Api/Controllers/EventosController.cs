using Microsoft.AspNetCore.Authorization;
using CadeLabs.Api.Seguranca;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Interfaces;
using CadeLabs.Domain.Enums;
using Microsoft.AspNetCore.Mvc;

namespace CadeLabs.Api.Controllers;

/// <summary>Serviço de recepção de dados: chuva do INAMET (decide o pagamento) e alertas do GGPEN (só avisam).</summary>
[ApiController]
[Route("api/v1/eventos")]
public class EventosController(IEventoProcessor processor) : ControllerBase
{
    /// <summary>Chuva de um dia numa estação. Repetir o mesmo dia actualiza a leitura (não duplica).</summary>
    [Authorize(Policy = Politicas.PodeCarregarDados)]
    [HttpPost("inamet/chuva")]
    public async Task<ActionResult<IngestaoResponse>> ChuvaInamet(ChuvaInametRequest request, CancellationToken ct) =>
        Ok(await processor.ProcessarChuvaAsync(request, OrigemDados.Inamet, ct));

    /// <summary>Alerta de seca numa província. Notifica quem tem apólice activa lá; não paga nada.</summary>
    [Authorize(Policy = Politicas.PodeCarregarDados)]
    [HttpPost("ggpen/alerta")]
    public async Task<ActionResult<AlertaResponse>> AlertaGgpen(AlertaGgpenRequest request, CancellationToken ct) =>
        Ok(await processor.ProcessarAlertaGgpenAsync(request, ct));

    [Authorize(Policy = Politicas.PodeVerCarteira)]
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<EventoResponse>>> List(int limit = 50, CancellationToken ct = default) =>
        Ok(await processor.ListEventosAsync(limit, ct));
}
