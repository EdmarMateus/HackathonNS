using CadeLabs.Api.Infra;
using CadeLabs.Api.Seguranca;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Interfaces;
using CadeLabs.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CadeLabs.Api.Controllers;

/// <summary>
/// Missões do Inspector (T3). Gestor e Operador criam e cancelam; o Inspector vê, inicia e conclui só as suas
/// (missão de outro Inspector → 404). Transições inválidas → 409 MISSAO_ESTADO_INVALIDO.
/// </summary>
[ApiController]
[Route("api/v1/missoes")]
public class MissoesController(IMissaoService service, IContaService contas) : ControllerBase
{
    [Authorize(Policy = Politicas.PodeGerirMissoes)]
    [HttpPost]
    public async Task<ActionResult<MissaoResponse>> Criar(CriarMissaoRequest request, CancellationToken ct)
    {
        var criada = await service.CriarAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = criada.Id }, criada);
    }

    /// <summary>Opções mínimas dos inspectors activos para atribuição de missões.</summary>
    [Authorize(Policy = Politicas.PodeGerirMissoes)]
    [HttpGet("inspectores")]
    public async Task<ActionResult<IReadOnlyList<InspectorOpcaoResponse>>> Inspectores(CancellationToken ct)
    {
        var pagina = await contas.ListarUtilizadoresAsync(PerfilUtilizador.Inspector, EstadoUtilizador.Activo, null, 1, 100, ct);
        return Ok(pagina.Itens.Select(x => new InspectorOpcaoResponse(x.Id, x.NomeCompleto)).ToList());
    }

    /// <summary>Filtros: inspectorId (ignorado para o Inspector), estado, tipo, parcelaId.</summary>
    [Authorize(Policy = Politicas.PodeVerMissoes)]
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<MissaoResponse>>> List([FromQuery] Guid? inspectorId, [FromQuery] EstadoMissao? estado,
        [FromQuery] TipoMissao? tipo, [FromQuery] Guid? parcelaId, CancellationToken ct) =>
        Ok(await service.ListAsync(inspectorId, estado, tipo, parcelaId, ct));

    [Authorize(Policy = Politicas.PodeVerMissoes)]
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<MissaoResponse>> Get(Guid id, CancellationToken ct) => Ok(await service.GetAsync(id, ct));

    /// <summary>Atribuida → EmCurso (Inspector a quem foi atribuída).</summary>
    [Authorize(Policy = Politicas.PodeExecutarMissoes)]
    [HttpPost("{id:guid}/iniciar")]
    [Idempotente]
    public async Task<ActionResult<MissaoResponse>> Iniciar(Guid id, CancellationToken ct) => Ok(await service.IniciarAsync(id, ct));

    /// <summary>EmCurso → Concluida, com relatório (≥ 20 caracteres). Não altera decisões nem eventos de sinistro.</summary>
    [Authorize(Policy = Politicas.PodeExecutarMissoes)]
    [HttpPost("{id:guid}/relatorio")]
    [Idempotente]
    public async Task<ActionResult<MissaoResponse>> Relatorio(Guid id, RelatorioMissaoRequest request, CancellationToken ct) =>
        Ok(await service.RelatorioAsync(id, request, ct));

    [Authorize(Policy = Politicas.PodeGerirMissoes)]
    [HttpPost("{id:guid}/cancelar")]
    public async Task<ActionResult<MissaoResponse>> Cancelar(Guid id, CancelarMissaoRequest request, CancellationToken ct) =>
        Ok(await service.CancelarAsync(id, request, ct));
}
