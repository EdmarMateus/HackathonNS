using CadeLabs.Api.Seguranca;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Services;
using CadeLabs.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CadeLabs.Api.Controllers;

/// <summary>
/// Leituras da área do agricultor (fecho da integração do front): zona da parcela (A03), eventos e pagamentos da apólice (A09) e visitas
/// (A11). O Cliente só vê o que é seu (outro → 404); Gestor e Operador vêem qualquer um; o Inspector não tem acesso (403).
/// </summary>
[ApiController]
[Route("api/v1")]
public class AreaAgricultorController(IAreaAgricultorService service) : ControllerBase
{
    /// <summary>A03: província, estado de cobertura da zona, se pode contratar e porquê, e a fonte Principal (nunca CHIRPS).</summary>
    [Authorize(Policy = Politicas.PodeGerirPropriaCarteira)]
    [HttpGet("parcelas/{id:guid}/zona")]
    public async Task<ActionResult<ZonaParcelaResponse>> Zona(Guid id, CancellationToken ct) => Ok(await service.ZonaParcelaAsync(id, ct));

    /// <summary>A09: eventos de sinistro da apólice com o valor medido, o limite e o pagamento (sem passos do motor nem decisores).</summary>
    [Authorize(Policy = Politicas.PodeVerDadosProprios)]
    [HttpGet("apolices/{id:guid}/eventos")]
    public async Task<ActionResult<PaginaNumeradaResponse<EventoAgricultorResponse>>> Eventos(Guid id, [FromQuery] int? pagina,
        [FromQuery] int? tamanho, CancellationToken ct) => Ok(await service.EventosApoliceAsync(id, pagina, tamanho, ct));

    /// <summary>A09: pagamentos de indemnização (PAY-…) da apólice. "Recebida" só quando o estado o diz.</summary>
    [Authorize(Policy = Politicas.PodeVerDadosProprios)]
    [HttpGet("apolices/{id:guid}/pagamentos")]
    public async Task<ActionResult<PaginaNumeradaResponse<PagamentoAgricultorResponse>>> Pagamentos(Guid id, [FromQuery] int? pagina,
        [FromQuery] int? tamanho, CancellationToken ct) => Ok(await service.PagamentosApoliceAsync(id, pagina, tamanho, ct));

    /// <summary>A11: visitas (missões) nas parcelas do agricultor, sem instruções internas nem dados do inspector. O staff indica agricultorId.</summary>
    [Authorize(Policy = Politicas.PodeVerDadosProprios)]
    [HttpGet("visitas")]
    public async Task<ActionResult<PaginaNumeradaResponse<VisitaAgricultorResponse>>> Visitas([FromQuery] Guid? agricultorId,
        [FromQuery] int? pagina, [FromQuery] int? tamanho, CancellationToken ct) => Ok(await service.VisitasAsync(agricultorId, pagina, tamanho, ct));
}

/// <summary>N08: listas do hub de dados (Gestor e Operador).</summary>
[ApiController]
[Route("api/v1")]
public class ListasDadosController(IListasDadosService service) : ControllerBase
{
    /// <summary>Backtests pedidos, os mais recentes primeiro (o resultado vem em cada item quando Concluido).</summary>
    [Authorize(Policy = Politicas.PodeVerCarteira)]
    [HttpGet("backtest")]
    public async Task<ActionResult<PaginaNumeradaResponse<TrabalhoResponse>>> Backtests([FromQuery] int? pagina, [FromQuery] int? tamanho,
        CancellationToken ct) => Ok(await service.TrabalhosAsync(TipoTrabalho.Backtest, pagina, tamanho, ct));

    /// <summary>Calibrações pedidas, as mais recentes primeiro.</summary>
    [Authorize(Policy = Politicas.PodeVerCarteira)]
    [HttpGet("calibracao")]
    public async Task<ActionResult<PaginaNumeradaResponse<TrabalhoResponse>>> Calibracoes([FromQuery] int? pagina, [FromQuery] int? tamanho,
        CancellationToken ct) => Ok(await service.TrabalhosAsync(TipoTrabalho.Calibracao, pagina, tamanho, ct));

    /// <summary>Ficheiros de dados recebidos (sem o conteúdo): nome, contrato, tamanho, quem e quando, uso permitido.</summary>
    [Authorize(Policy = Politicas.PodeCarregarDados)]
    [HttpGet("ficheiros-dados")]
    public async Task<ActionResult<PaginaNumeradaResponse<FicheiroDadosResumoResponse>>> Ficheiros([FromQuery] int? pagina, [FromQuery] int? tamanho,
        CancellationToken ct) => Ok(await service.FicheirosAsync(pagina, tamanho, ct));
}
