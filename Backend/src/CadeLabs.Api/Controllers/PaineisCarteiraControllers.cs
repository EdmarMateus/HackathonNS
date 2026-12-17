using CadeLabs.Api.Seguranca;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Services;
using CadeLabs.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CadeLabs.Api.Controllers;

/// <summary>A3: fila de trabalho do Gestor e do Operador (alimenta a "Fila prioritária" e o contador de "Casos e triagem").</summary>
[Authorize(Policy = Politicas.PodeVerCarteira)]
[ApiController]
[Route("api/v1/fila-trabalho")]
public class FilaTrabalhoController(IFilaTrabalhoService service) : ControllerBase
{
    /// <summary>Itens por tratar (tipo: Proposta, Pagamento, Caso, Evento, Fonte, Relatorio), ordenados por prioridade e prazo.</summary>
    [HttpGet]
    public async Task<ActionResult<PaginaNumeradaResponse<ItemFilaResponse>>> List([FromQuery] string? tipo, [FromQuery] PrioridadeFila? prioridade,
        [FromQuery] string? estado, [FromQuery] Provincia? provincia, [FromQuery] int? pagina, [FromQuery] int? tamanho, CancellationToken ct) =>
        Ok(await service.ListAsync(tipo, prioridade, estado, provincia, pagina, tamanho, ct));

    [HttpGet("contagem")]
    [ResponseCache(Duration = 15, Location = ResponseCacheLocation.Client)]
    public async Task<ActionResult<ContagemFilaResponse>> Contagem(CancellationToken ct) => Ok(await service.ContagemAsync(ct));
}

/// <summary>A1: resolve uma referência legível (PROP-…, AGP-…, EVT-…, PR-…, PAY-…, MS-…) para o tipo e o id.</summary>
[Authorize(Policy = Politicas.PodeVerCarteira)]
[ApiController]
[Route("api/v1/referencias")]
public class ReferenciasLegiveisController(ICarteiraService service) : ControllerBase
{
    [HttpGet("{referencia}")]
    public async Task<ActionResult<ReferenciaResolvidaResponse>> Resolver(string referencia, CancellationToken ct) =>
        Ok(await service.ResolverReferenciaAsync(referencia, ct));
}

/// <summary>A6: cobranças do prémio (staff).</summary>
[Authorize(Policy = Politicas.PodeVerCarteira)]
[ApiController]
[Route("api/v1/cobrancas")]
public class CobrancasController(ICarteiraService service) : ControllerBase
{
    /// <summary>Estado: Pendente, Paga, Expirada (pendente com a proposta expirada) ou Excepcao (falhada).</summary>
    [HttpGet]
    public async Task<ActionResult<PaginaNumeradaResponse<CobrancaItemResponse>>> List([FromQuery] EstadoCobranca? estado, [FromQuery] Provincia? provincia,
        [FromQuery] string? q, [FromQuery] int? pagina, [FromQuery] int? tamanho, CancellationToken ct) =>
        Ok(await service.CobrancasAsync(estado, provincia, q, pagina, tamanho, ct));
}

/// <summary>A7: pagamentos de indemnização (PAY-…), com separação de funções na autorização.</summary>
[ApiController]
[Route("api/v1/pagamentos")]
public class PagamentosController(IPagamentoIndemnizacaoService service) : ControllerBase
{
    /// <summary>Estado: AAutorizar, Reservada, Enviada, Recebida, Rejeitada ou Excepcao.</summary>
    [Authorize(Policy = Politicas.PodeVerCarteira)]
    [HttpGet]
    public async Task<ActionResult<PaginaNumeradaResponse<PagamentoListaItemResponse>>> List([FromQuery] EstadoPagamentoIndemnizacao? estado,
        [FromQuery] Provincia? provincia, [FromQuery] string? q, [FromQuery] int? pagina, [FromQuery] int? tamanho, CancellationToken ct) =>
        Ok(await service.ListAsync(estado, provincia, q, pagina, tamanho, ct));

    /// <summary>Detalhe com o cálculo, as etapas (Calculada, Reservada, Enviada, Recebida), quem criou, decidiu e autorizou.</summary>
    [Authorize(Policy = Politicas.PodeVerCarteira)]
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<PagamentoDetalheResponse>> Get(Guid id, CancellationToken ct) => Ok(await service.GetAsync(id, ct));

    /// <summary>Autoriza e emite a ordem (simulação). Só o Gestor; quem criou o pagamento ou decidiu o evento recebe 403 SEPARACAO_DE_FUNCOES.</summary>
    [Authorize(Policy = Politicas.PodeAutorizarPagamentos)]
    [HttpPost("{id:guid}/autorizar")]
    public async Task<ActionResult<PagamentoDetalheResponse>> Autorizar(Guid id, CancellationToken ct) => Ok(await service.AutorizarAsync(id, ct));

    /// <summary>Rejeita (motivo com 5 a 500 caracteres). Só o Gestor.</summary>
    [Authorize(Policy = Politicas.PodeAutorizarPagamentos)]
    [HttpPost("{id:guid}/rejeitar")]
    public async Task<ActionResult<PagamentoDetalheResponse>> Rejeitar(Guid id, RejeitarPagamentoRequest request, CancellationToken ct) =>
        Ok(await service.RejeitarAsync(id, request, ct));
}
