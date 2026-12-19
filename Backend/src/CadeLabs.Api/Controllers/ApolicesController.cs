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

    /// <summary>Alterações registadas a esta apólice. A apólice emitida nunca muda.</summary>
    [Authorize(Policy = Politicas.PodeVerDadosProprios)]
    [HttpGet("{id:guid}/endossos")]
    public async Task<ActionResult<IReadOnlyList<EndossoResponse>>> Endossos(Guid id, CancellationToken ct) => Ok(await service.ListEndossosAsync(id, ct));

    /// <summary>Regista um endosso (motivo e alterações).</summary>
    [Authorize(Policy = Politicas.PodeVerCarteira)]
    [HttpPost("{id:guid}/endossos")]
    public async Task<ActionResult<EndossoResponse>> CriarEndosso(Guid id, CriarEndossoRequest request, CancellationToken ct) =>
        Ok(await service.CriarEndossoAsync(id, request, ct));

    /// <summary>Prémio em camadas, índice do período (acumulado, normal, limites), decisão, fontes e linha do tempo.</summary>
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

    /// <summary>Índice da campanha (A.5) dia a dia, com os limites dos níveis e a frase do estado. Provisório até haver evento: não gera pagamento.</summary>
    [Authorize(Policy = Politicas.PodeVerDadosProprios)]
    [HttpGet("{id:guid}/indice")]
    public async Task<ActionResult<IndiceApoliceResponse>> Indice(Guid id, [FromServices] IIndiceApoliceService indice, CancellationToken ct) =>
        Ok(await indice.ObterAsync(id, ct));

    /// <summary>A10: chuva diária da apólice nos últimos dias (1 a 366, por omissão 30), com o limite e a fonte. A fonte é sempre a
    /// Principal da zona (INAMET quando houver), nunca uma grelha de satélite; dias sem valor ficam a null.</summary>
    [Authorize(Policy = Politicas.PodeVerDadosProprios)]
    [HttpGet("{id:guid}/clima")]
    public async Task<ActionResult<ClimaApoliceResponse>> Clima(Guid id, [FromServices] IClimaApoliceService clima, CancellationToken ct,
        [FromQuery] int dias = 30) => Ok(await clima.ClimaAsync(id, dias, ct));
}
