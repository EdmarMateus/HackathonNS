using Microsoft.AspNetCore.Authorization;
using CadeLabs.Api.Seguranca;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Interfaces;
using CadeLabs.Domain.Enums;
using CadeLabs.Application.Services;
using CadeLabs.Api.Infra;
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

    /// <summary>Temperaturas recebidas com a chuva do INAMET (estação antiga). Guardadas, não entram no cálculo.</summary>
    [Authorize(Policy = Politicas.PodeVerCarteira)]
    [HttpGet("inamet/temperaturas/{estacaoId:guid}")]
    public async Task<ActionResult<IReadOnlyList<TemperaturaResponse>>> Temperaturas(Guid estacaoId, [FromQuery] DateOnly? de, [FromQuery] DateOnly? ate,
        [FromServices] CadeLabs.Application.Services.IGeoespacialService geo, CancellationToken ct) => Ok(await geo.TemperaturasAsync(estacaoId, de, ate, ct));

    /// <summary>Alerta de seca numa província. Notifica quem tem apólice activa lá; não paga nada.</summary>
    [Authorize(Policy = Politicas.PodeCarregarDados)]
    [HttpPost("ggpen/alerta")]
    public async Task<ActionResult<AlertaResponse>> AlertaGgpen(AlertaGgpenRequest request, CancellationToken ct) =>
        Ok(await processor.ProcessarAlertaGgpenAsync(request, ct));

    [Authorize(Policy = Politicas.PodeVerCarteira)]
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<EventoResponse>>> List(int limit = 50, CancellationToken ct = default) =>
        Ok(await processor.ListEventosAsync(limit, ct));

    // P6 (noite): eventos de sinistro. GET /eventos continua a listar os dados recebidos; os sinistros estão em /eventos/sinistros.

    /// <summary>Avalia a campanha de uma apólice com os dados consolidados (A.5). Um pedido repetido (apólice, campanha, tipo e nível) é ignorado
    /// e registado como duplicado. Se ainda não se pode decidir: 409 EVENTO_POR_DETERMINAR.</summary>
    [Authorize(Policy = Politicas.PodeVerCarteira)]
    [HttpPost("gerar")]
    public async Task<ActionResult<EventoSinistroResponse>> Gerar(GerarEventoRequest request, [FromServices] IEventoSinistroService sinistros, CancellationToken ct) =>
        Ok(await sinistros.GerarAsync(request, ct));

    /// <summary>
    /// Corre já um ciclo da avaliação automática (o worker fá-lo de hora a hora): excesso assim que passa um limite com dados
    /// consolidados, seca depois do fim do período. Repetir não duplica.
    /// </summary>
    [Authorize(Policy = Politicas.PodeCarregarDados)]
    [HttpPost("gerar-automatico")]
    public async Task<ActionResult<CicloGeracaoResponse>> GerarAutomatico([FromServices] CadeLabs.Application.Services.IEventosAutomaticosService auto,
        CancellationToken ct) => Ok(await auto.CicloAsync(ct));

    /// <summary>Fecho dos dados (D11 e): evidência do evento — entradas gravadas, regra, passos, decisões e trilho de auditoria.</summary>
    [Authorize(Policy = Politicas.PodeVerCarteira)]
    [HttpGet("{id:guid}/evidencia")]
    public async Task<ActionResult<EvidenciaEventoResponse>> Evidencia(Guid id, [FromServices] CadeLabs.Application.Services.IEventosAutomaticosService auto,
        CancellationToken ct) => Ok(await auto.EvidenciaAsync(id, ct));

    /// <summary>Sem os parâmetros novos: a lista antiga (array, até limit). Com consenso, produtoId, provincia, janelaDe, janelaAte, q,
    /// pagina ou tamanho (A8): página com referência, apólice, agricultor, província, produto, janela, chuva, nível, valor e consenso.</summary>
    [Authorize(Policy = Politicas.PodeVerCarteira)]
    [HttpGet("sinistros")]
    [ProducesResponseType(typeof(PaginaNumeradaResponse<EventoListaItemResponse>), 200)]
    public async Task<IActionResult> ListSinistros(Guid? apoliceId, EstadoEventoSinistro? estado,
        [FromServices] IEventoSinistroService sinistros, [FromServices] ICarteiraService carteira, [FromQuery] EstadoConsensoJanela? consenso,
        [FromQuery] Guid? produtoId, [FromQuery] Provincia? provincia, [FromQuery] DateOnly? janelaDe, [FromQuery] DateOnly? janelaAte,
        [FromQuery] string? q, [FromQuery] int? pagina, [FromQuery] int? tamanho, int limit = 50, CancellationToken ct = default) =>
        consenso is null && produtoId is null && provincia is null && janelaDe is null && janelaAte is null && q is null && pagina is null && tamanho is null
            ? Ok(await sinistros.ListAsync(apoliceId, estado, limit, ct))
            : Ok(await carteira.EventosAsync(new FiltroEventos(pagina ?? 1, tamanho ?? 20, estado, consenso, produtoId, provincia, janelaDe,
                janelaAte, apoliceId, q), ct));

    /// <summary>Pedidos repetidos que foram ignorados.</summary>
    [Authorize(Policy = Politicas.PodeVerCarteira)]
    [HttpGet("duplicados")]
    public async Task<ActionResult<IReadOnlyList<PedidoDuplicadoResponse>>> Duplicados([FromServices] IEventoSinistroService sinistros, int limit = 50, CancellationToken ct = default) =>
        Ok(await sinistros.ListDuplicadosAsync(limit, ct));

    /// <summary>Eventos em que a chuva e a vegetação (NDVI, GGPEN) não batem certo. Só aviso: não muda o valor.</summary>
    [Authorize(Policy = Politicas.PodeVerCarteira)]
    [HttpGet("risco-base")]
    public async Task<ActionResult<IReadOnlyList<RiscoBaseResponse>>> RiscoBase([FromServices] IEventoSinistroService sinistros, int limit = 50, CancellationToken ct = default) =>
        Ok(await sinistros.ListRiscoBaseAsync(limit, ct));

    /// <summary>Leituras negativas ou acima do máximo diário, à espera de confirmação do INAMET (A.7).</summary>
    [Authorize(Policy = Politicas.PodeVerCarteira)]
    [HttpGet("inamet/quarentena")]
    public async Task<ActionResult<IReadOnlyList<LeituraQuarentenaResponse>>> Quarentena([FromServices] IQuarentenaChuvaService quarentena, CancellationToken ct) =>
        Ok(await quarentena.ListAsync(ct));

    /// <summary>Confirmar (passa a contar) ou apagar uma leitura em quarentena, com motivo.</summary>
    [Authorize(Policy = Politicas.PodeDecidir)]
    [HttpPost("inamet/quarentena/{id:guid}/decisao")]
    public async Task<IActionResult> DecidirQuarentena(Guid id, DecisaoQuarentenaRequest request, [FromServices] IQuarentenaChuvaService quarentena, CancellationToken ct)
    {
        await quarentena.DecidirAsync(id, request, ct);
        return NoContent();
    }

    /// <summary>Janelas das apólices activas e eventos de sinistro pendentes.</summary>
    [Authorize(Policy = Politicas.PodeVerCarteira)]
    [HttpGet("monitorizacao")]
    public async Task<ActionResult<MonitorizacaoResponse>> Monitorizacao([FromServices] IEventoSinistroService sinistros, CancellationToken ct) =>
        Ok(await sinistros.MonitorizarAsync(ct));

    [Authorize(Policy = Politicas.PodeVerCarteira)]
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<EventoSinistroResponse>> GetSinistro(Guid id, [FromServices] IEventoSinistroService sinistros, CancellationToken ct) =>
        Ok(await sinistros.GetAsync(id, ct));

    /// <summary>Soma outra vez a série gravada na evidência, confirma o hash e recalcula: tem de dar o mesmo valor (A.6).</summary>
    [Authorize(Policy = Politicas.PodeVerCarteira)]
    [HttpGet("{id:guid}/reproduzir")]
    [HttpGet("{id:guid}/recalculo")]
    public async Task<ActionResult<RecalculoEventoResponse>> Recalculo(Guid id, [FromServices] IEventoSinistroService sinistros, CancellationToken ct) =>
        Ok(await sinistros.RecalcularAsync(id, ct));

    /// <summary>Decisão do Operador (aprovar ou rejeitar) com motivo, para eventos Em revisão ou Confirmado.</summary>
    [Authorize(Policy = Politicas.PodeDecidir)]
    [HttpPost("{id:guid}/decisao")]
    public async Task<ActionResult<EventoSinistroResponse>> Decisao(Guid id, DecisaoEventoRequest request, [FromServices] IEventoSinistroService sinistros, CancellationToken ct) =>
        Ok(await sinistros.DecidirAsync(id, request, ct));

    /// <summary>Ordem de pagamento simulada da indemnização de um evento Aprovado (repetir devolve a mesma). Ainda não é recebido.</summary>
    [Authorize(Policy = Politicas.PodeDecidir)]
    [HttpPost("{id:guid}/pagamento-simulado")]
    public async Task<ActionResult<EventoSinistroResponse>> PagamentoSimulado(Guid id, [FromServices] IEventoSinistroService sinistros, CancellationToken ct) =>
        Ok(await sinistros.PagarSimuladoAsync(id, ct));

    /// <summary>Confirma a ordem de pagamento simulada: o evento fica Pago (pagamento recebido). Só em Development, Staging e Testing.</summary>
    [Authorize(Policy = Politicas.PodeDecidir)]
    [HttpPost("{id:guid}/pagamento-simulado/confirmar")]
    public async Task<ActionResult<EventoSinistroResponse>> ConfirmarPagamento(Guid id, [FromServices] IEventoSinistroService sinistros,
        [FromServices] IWebHostEnvironment ambiente, CancellationToken ct)
    {
        if (!(ambiente.IsDevelopment() || ambiente.IsStaging() || ambiente.IsEnvironment("Testing")))
            return NotFound();
        return Ok(await sinistros.ConfirmarPagamentoSimuladoAsync(id, ct));
    }
}
