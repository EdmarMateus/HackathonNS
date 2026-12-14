using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Authorization;
using CadeLabs.Api.Seguranca;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Interfaces;
using CadeLabs.Domain.Exceptions;
using Microsoft.AspNetCore.Mvc;

namespace CadeLabs.Api.Controllers;

/// <summary>Camadas geográficas em GeoJSON (ex.: limites agrícolas do GGPEN) para validar pontos de parcelas.</summary>
[ApiController]
[Route("api/v1")]
public class CamadasController(ICamadaGeograficaService service) : ControllerBase
{
    /// <summary>Recebe um GeoJSON (multipart "ficheiro" ou corpo) com ?nome=&amp;origem=GGPEN. Ordem das coordenadas: [longitude, latitude].</summary>
    [Authorize(Policy = Politicas.PodeCarregarDados)]
    [EnableRateLimiting(Politicas.LimiteUploads)]
    [HttpPost("camadas")]
    [RequestSizeLimit(30 * 1024 * 1024)]
    public async Task<ActionResult<CamadaGeograficaResponse>> Receber([FromQuery] string? nome, [FromQuery] string? origem, CancellationToken ct)
    {
        var (nomeLido, conteudo) = await ObservacoesController.LerCorpoAsync(Request, ct);
        var camada = await service.ReceberAsync(nome ?? nomeLido, origem ?? "", conteudo, ct);
        return camada.Nova ? StatusCode(StatusCodes.Status201Created, camada) : Ok(camada);
    }

    [Authorize(Policy = Politicas.PodeVerCarteira)]
    [HttpGet("camadas")]
    public async Task<ActionResult<IReadOnlyList<CamadaGeograficaResponse>>> List(CancellationToken ct) => Ok(await service.ListAsync(ct));

    /// <summary>O ponto (?latitude=&amp;longitude=) está dentro de algum polígono da camada? A fronteira conta como dentro.</summary>
    [Authorize(Policy = Politicas.PodeVerCarteira)]
    [HttpGet("camadas/{id:guid}/contem")]
    public async Task<ActionResult<PontoNaCamadaResponse>> Contem(Guid id, [FromQuery] double? latitude, [FromQuery] double? longitude, CancellationToken ct)
    {
        if (latitude is null || longitude is null)
            throw new ValidacaoException("CAMPO_OBRIGATORIO", "latitude", "Indique latitude e longitude.");
        return Ok(await service.ContemAsync(id, latitude.Value, longitude.Value, ct));
    }

    /// <summary>Valida o ponto da parcela contra os limites da camada (?camadaId=).</summary>
    [Authorize(Policy = Politicas.PodeVerCarteira)]
    [HttpGet("parcelas/{id:guid}/limites")]
    public async Task<ActionResult<PontoNaCamadaResponse>> LimitesParcela(Guid id, [FromQuery] Guid? camadaId, CancellationToken ct) =>
        camadaId is null
            ? throw new ValidacaoException("CAMPO_OBRIGATORIO", "camadaId", "Indique a camada (camadaId).")
            : Ok(await service.ValidarParcelaAsync(id, camadaId.Value, ct));
}
