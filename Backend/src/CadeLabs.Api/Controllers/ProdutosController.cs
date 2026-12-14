using Microsoft.AspNetCore.Authorization;
using CadeLabs.Api.Seguranca;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace CadeLabs.Api.Controllers;

/// <summary>Produtos e parâmetros, versionados: editar = publicar uma nova versão.</summary>
[ApiController]
[Route("api/v1/produtos")]
public class ProdutosController(IProdutoService service) : ControllerBase
{
    /// <summary>Versões activas (uma por cultura). Com incluirInactivas=true devolve também as versões antigas.</summary>
    [Authorize(Policy = Politicas.PodeVerDadosProprios)]
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ProdutoResponse>>> List([FromQuery] bool incluirInactivas, CancellationToken ct) =>
        Ok(await service.ListAsync(incluirInactivas, ct));

    /// <summary>Histórico de versões do mesmo produto (da mais recente para a mais antiga).</summary>
    [Authorize(Policy = Politicas.PodeVerCarteira)]
    [HttpGet("{id:guid}/versoes")]
    public async Task<ActionResult<IReadOnlyList<ProdutoResponse>>> Versoes(Guid id, CancellationToken ct) =>
        Ok(await service.ListVersoesAsync(id, ct));

    /// <summary>Compara os parâmetros actuais com os propostos. Nunca grava nada.</summary>
    [Authorize(Policy = Politicas.PodeConfigurar)]
    [HttpPost("{id:guid}/simular-impacto")]
    public async Task<ActionResult<SimulacaoImpactoResponse>> SimularImpacto(Guid id, ParametrosProdutoRequest request, CancellationToken ct) =>
        Ok(await service.SimularImpactoAsync(id, request, ct));

    /// <summary>Publica a versão n+1 (activa); a anterior fica inactiva. As apólices existentes mantêm a versão contratada.</summary>
    [Authorize(Policy = Politicas.PodeConfigurar)]
    [HttpPost("{id:guid}/versoes")]
    public async Task<ActionResult<ProdutoResponse>> CriarVersao(Guid id, NovaVersaoProdutoRequest request, CancellationToken ct)
    {
        var criada = await service.CriarVersaoAsync(id, request, ct);
        return CreatedAtAction(nameof(Versoes), new { id = criada.Id }, criada);
    }
}
