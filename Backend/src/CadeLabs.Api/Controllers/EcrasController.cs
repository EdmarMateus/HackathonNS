using CadeLabs.Api.Seguranca;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CadeLabs.Api.Controllers;

/// <summary>Ecrãs agregados para o front (fecho T7): um pedido por ecrã, com as mesmas regras de cada recurso.</summary>
[ApiController]
[Route("api/v1/ecras")]
public class EcrasController(IEcrasService service) : ControllerBase
{
    /// <summary>Apólice, proposta, parcela e fazenda, pagamentos, eventos, resumo da explicação, avisos e proximasAccoes.
    /// O Cliente só a sua (outra → 404) e sem eventos nem indemnizações da carteira.</summary>
    [Authorize(Policy = Politicas.PodeVerDadosProprios)]
    [HttpGet("apolice/{id:guid}")]
    public async Task<ActionResult<EcraApoliceResponse>> Apolice(Guid id, CancellationToken ct) => Ok(await service.ApoliceAsync(id, ct));

    /// <summary>Resumo, indicadores, cobertura, monitorização, eventos em revisão, parâmetros pendentes, missões abertas e avisos.</summary>
    [Authorize(Policy = Politicas.PodeVerCarteira)]
    [HttpGet("painel-gestor")]
    public async Task<ActionResult<EcraPainelGestorResponse>> PainelGestor(CancellationToken ct) => Ok(await service.PainelGestorAsync(ct));

    /// <summary>A10 (A01): início do agricultor: saudação, fazenda, campanha, apólice com estado de cobertura, próxima acção, chuva dos
    /// últimos 30 dias da fonte principal (nunca CHIRPS), indemnização e notificações por ler. O staff indica agricultorId.</summary>
    [Authorize(Policy = Politicas.PodeVerDadosProprios)]
    [HttpGet("inicio-agricultor")]
    public async Task<ActionResult<InicioAgricultorResponse>> InicioAgricultor([FromQuery] Guid? agricultorId,
        [FromServices] IEcrasCampoService ecras, CancellationToken ct) => Ok(await ecras.InicioAgricultorAsync(agricultorId, ct));

    /// <summary>A10 (I01): início do inspector: missões atribuídas e prioritárias, visitas agendadas, rascunhos por enviar e próximas
    /// tarefas. O staff indica inspectorId.</summary>
    [Authorize(Policy = Politicas.PodeVerMissoes)]
    [HttpGet("inspector-inicio")]
    public async Task<ActionResult<InspectorInicioResponse>> InspectorInicio([FromQuery] Guid? inspectorId,
        [FromServices] IEcrasCampoService ecras, CancellationToken ct) => Ok(await ecras.InspectorInicioAsync(inspectorId, ct));
}
