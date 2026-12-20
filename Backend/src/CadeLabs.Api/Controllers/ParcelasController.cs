using Microsoft.AspNetCore.Authorization;
using CadeLabs.Api.Seguranca;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace CadeLabs.Api.Controllers;

/// <summary>O Cliente só chega às suas (404 nas alheias); Gestor e Operador a toda a carteira.</summary>
[Authorize(Policy = Politicas.PodeGerirPropriaCarteira)]
[ApiController]
[Route("api/v1/parcelas")]
public class ParcelasController(IParcelaService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ParcelaResponse>>> List(Guid? fazendaId, CancellationToken ct) =>
        Ok(await service.ListAsync(fazendaId, ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ParcelaResponse>> GetById(Guid id, CancellationToken ct) =>
        Ok(await service.GetByIdAsync(id, ct));

    [HttpPost]
    public async Task<ActionResult<ParcelaResponse>> Create(CreateParcelaRequest request, CancellationToken ct)
    {
        var created = await service.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    /// <summary>Alterar nome e/ou área.</summary>
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<ParcelaResponse>> Update(Guid id, UpdateParcelaRequest request, CancellationToken ct) =>
        Ok(await service.UpdateAsync(id, request, ct));

    /// <summary>Marca a parcela no mapa: ponto ou polígono em GeoJSON. Mede a área do polígono.</summary>
    [HttpPut("{id:guid}/geometria")]
    public async Task<ActionResult<ParcelaResponse>> DefinirGeometria(Guid id, DefinirGeometriaRequest request, CancellationToken ct) =>
        Ok(await service.DefinirGeometriaAsync(id, request, ct));

    /// <summary>Chuva típica de cada mês (P50), período de cobertura e melhor época para semear a cultura (?cultura=Milho; por omissão, a da parcela).</summary>
    [HttpGet("{id:guid}/chuva-mensal")]
    public async Task<ActionResult<ClimaMensalResponse>> ChuvaMensal(Guid id, [FromQuery] CadeLabs.Domain.Enums.Cultura? cultura,
        [FromServices] CadeLabs.Application.Services.IClimaMensalService clima, CancellationToken ct) => Ok(await clima.ObterAsync(id, cultura, ct));

    /// <summary>Culturas da parcela (todas as campanhas, ou só ?campanha=2026/2027).</summary>
    [HttpGet("{id:guid}/culturas")]
    public async Task<ActionResult<IReadOnlyList<ParcelaCulturaResponse>>> Culturas(Guid id, [FromQuery] string? campanha, CancellationToken ct) =>
        Ok(await service.ListCulturasAsync(id, campanha, ct));

    /// <summary>Substitui as culturas de uma campanha (consórcio). Soma ≤ 100%, sem repetir, no máximo 3 (configurável).</summary>
    [HttpPut("{id:guid}/culturas")]
    public async Task<ActionResult<ParcelaResponse>> DefinirCulturas(Guid id, DefinirCulturasRequest request, CancellationToken ct) =>
        Ok(await service.DefinirCulturasAsync(id, request, ct));
}
