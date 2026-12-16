using CadeLabs.Api.Seguranca;
using System.Security.Cryptography;
using System.Text.Json;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace CadeLabs.Api.Controllers;

/// <summary>
/// Cobertura de dados por província (P1g, só nível província): que províncias têm dados e onde se pode vender.
/// O estado é sempre calculado (estações validadas com série, células da grelha, calibração); nunca se escreve à mão.
/// Leitura para qualquer utilizador autenticado.
/// </summary>
[ApiController]
[Authorize(Policy = Politicas.PodeVerCarteira)] // leitura: Gestor e Operador (fecho T6)
[Route("api/v1/cobertura")]
public class CoberturaController(ICoberturaService service, IOptions<JsonOptions> json) : ControllerBase
{
    /// <summary>Segundos de cache do mapa no cliente (curto: o estado muda quando entra uma estação nova).</summary>
    private const int CacheSegundos = 60;

    /// <summary>Províncias por estado (SemDados, SoGrelha, EstacaoParcial, Calibrada) e se são vendáveis.</summary>
    [HttpGet("resumo")]
    [ProducesResponseType<CoberturaResumoResponse>(200)]
    public async Task<IActionResult> Resumo(CancellationToken ct) => Ok(await service.ResumoAsync(ct));

    /// <summary>
    /// Mapa GeoJSON (FeatureCollection): uma Feature por província, com o polígono ou, sem polígono próprio, o ponto do centroide.
    /// Propriedades: codigo, nome, estado, corToken (sem_dados | so_grelha | parcial | calibrada), numeroEstacoes, anosDeSerie,
    /// distanciaEstacaoMaisProximaKm, vendavel, limiteAnterior2024, ultimaActualizacao. Campo "atribuicao" no topo (obrigatório).
    /// ETag e cache curto: com If-None-Match igual devolve 304.
    /// </summary>
    /// <param name="nivel">Só "provincia" (por omissão).</param>
    /// <param name="produtoId">Opcional: "vendavel" passa a considerar também o produto (activo e da região).</param>
    [HttpGet("mapa")]
    [ProducesResponseType<MapaCoberturaResponse>(200)]
    [ProducesResponseType(304)]
    public async Task<IActionResult> Mapa(string? nivel, Guid? produtoId, CancellationToken ct)
    {
        var mapa = await service.MapaAsync(nivel, produtoId, ct);
        var bytes = JsonSerializer.SerializeToUtf8Bytes(mapa, json.Value.JsonSerializerOptions);
        var etag = $"\"{Convert.ToHexString(SHA256.HashData(bytes))[..32]}\"";
        Response.Headers.ETag = etag;
        Response.Headers.CacheControl = $"private, max-age={CacheSegundos}";
        if (Request.Headers.IfNoneMatch.Any(v => v is not null && v.Split(',').Any(x => x.Trim() == etag)))
            return StatusCode(StatusCodes.Status304NotModified);
        return File(bytes, "application/geo+json; charset=utf-8");
    }

    /// <summary>Detalhe de uma província: estado, estações, porquê este estado, o que falta para subir, alertas e avisos.</summary>
    /// <param name="codigo">Código da zona (ex.: "Huila", "IcoloEBengo") ou o nome ("Huíla").</param>
    [HttpGet("zonas/{codigo}")]
    [ProducesResponseType<ZonaCoberturaResponse>(200)]
    public async Task<IActionResult> Zona(string codigo, CancellationToken ct) => Ok(await service.ZonaAsync(codigo, ct));
}
