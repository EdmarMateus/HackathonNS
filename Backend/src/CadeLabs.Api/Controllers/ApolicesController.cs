using Microsoft.AspNetCore.Authorization;
using CadeLabs.Api.Seguranca;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Services;
using CadeLabs.Domain.Enums;
using CadeLabs.Api.Infra;
using Microsoft.AspNetCore.Mvc;

namespace CadeLabs.Api.Controllers;

[ApiController]
[Route("api/v1/apolices")]
public class ApolicesController(IApoliceService service) : ControllerBase
{
    /// <summary>Sem os parâmetros novos: a lista antiga (array). Com estado, produtoId, provincia, q, pagina ou tamanho (A5): página com
    /// agricultor, fazenda, parcela, produto, capital, prémio, vigência, estado, estadoCobertura (calculado) e etapas.</summary>
    [Authorize(Policy = Politicas.PodeVerDadosProprios)]
    [HttpGet]
    [ProducesResponseType(typeof(PaginaNumeradaResponse<ApoliceListaItemResponse>), 200)]
    public async Task<IActionResult> List(Guid? agricultorId, [FromServices] ICarteiraService carteira, [FromQuery] EstadoApolice? estado,
        [FromQuery] Guid? produtoId, [FromQuery] Provincia? provincia, [FromQuery] string? q, [FromQuery] int? pagina, [FromQuery] int? tamanho,
        CancellationToken ct) =>
        estado is null && produtoId is null && provincia is null && q is null && pagina is null && tamanho is null
            ? Ok(await service.ListAsync(agricultorId, ct))
            : Ok(await carteira.ApolicesAsync(estado, produtoId, provincia, q, pagina, tamanho, ct));

    [Authorize(Policy = Politicas.PodeVerDadosProprios)]
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ApoliceResponse>> GetById(Guid id, CancellationToken ct) =>
        Ok(await service.GetByIdAsync(id, ct));

    /// <summary>Pedido de adesão. Se não for elegível, a apólice fica Recusada com o motivo.</summary>
    [Authorize(Policy = Politicas.PodeVerCarteira)]
    [HttpPost]
    public async Task<ActionResult<ApoliceResponse>> Create(CreateApoliceRequest request, CancellationToken ct)
    {
        var created = await service.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    /// <summary>Prémio (passos), fases (janela, acumulado, gatilho, saída, severidade, valor), decisão, fontes e linha do tempo.</summary>
    [Authorize(Policy = Politicas.PodeVerDadosProprios)]
    [HttpGet("{id:guid}/explicacao")]
    public async Task<ActionResult<ExplicacaoResponse>> Explicacao(
        Guid id, [FromServices] IExplicacaoService explicacao, CancellationToken ct) =>
        Ok(await explicacao.GetAsync(id, ct));

    /// <summary>Simula o pagamento ao agricultor da indemnização calculada.</summary>
    [Authorize(Policy = Politicas.PodeDecidir)]
    [HttpPost("{id:guid}/indemnizacao/pagamento-simulado")]
    public async Task<ActionResult<IndemnizacaoResponse>> PagarIndemnizacao(Guid id, CancellationToken ct) =>
        Ok(await service.PagarIndemnizacaoSimuladaAsync(id, ct));

    [Authorize(Policy = Politicas.PodeVerCarteira)]
    [HttpPost("{id:guid}/pagamento-simulado")]
    public async Task<ActionResult<ApoliceResponse>> PagarSimulado(Guid id, CancellationToken ct) =>
        Ok(await service.PagarSimuladoAsync(id, ct));

    /// <summary>A10: chuva diária da apólice nos últimos dias (1 a 366, por omissão 30), com o limite e a fonte. A fonte é sempre a
    /// Principal da zona (INAMET quando houver), nunca uma grelha de satélite; dias sem valor ficam a null.</summary>
    [Authorize(Policy = Politicas.PodeVerDadosProprios)]
    [HttpGet("{id:guid}/clima")]
    public async Task<ActionResult<ClimaApoliceResponse>> Clima(Guid id, [FromServices] IClimaApoliceService clima, CancellationToken ct,
        [FromQuery] int dias = 30) => Ok(await clima.ClimaAsync(id, dias, ct));

    /// <summary>Avalia os gatilhos (ausência ou excesso de chuva) cruzando todas as fontes disponíveis (CHIRPS, COPERNICUS, ECMWF, ERA5, INAMET, GGPEN). Só dispara com ≥ 2 fontes.</summary>
    [Authorize(Policy = Politicas.PodeVerDadosProprios)]
    [HttpGet("{id:guid}/avaliacao-fontes")]
    public async Task<ActionResult<AvaliacaoMultiFonteApoliceResponse>> AvaliacaoFontes(
        Guid id, [FromServices] IGatilhoMultiFonteService multiFonte, CancellationToken ct) =>
        Ok(await multiFonte.AvaliarAsync(id, ct));

    /// <summary>Simula ou persiste a avaliação multi-fonte (≥ 2 fontes) para testar fluxos de seca ou excesso de chuva.</summary>
    [Authorize(Policy = Politicas.PodeVerDadosProprios)]
    [HttpPost("{id:guid}/avaliacao-fontes/simular")]
    public async Task<ActionResult<AvaliacaoMultiFonteApoliceResponse>> SimularAvaliacaoFontes(
        Guid id, SimularGatilhoMultiFonteRequest request, [FromServices] IGatilhoMultiFonteService multiFonte, CancellationToken ct) =>
        Ok(await multiFonte.SimularAsync(id, request, ct));
}
