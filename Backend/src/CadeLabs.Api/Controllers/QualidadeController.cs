using CadeLabs.Api.Seguranca;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Services;
using CadeLabs.Application.Trabalhos;
using CadeLabs.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CadeLabs.Api.Controllers;

/// <summary>Estado dos dados por fonte (fecho dos dados, D2): ingestão, frescura, qualidade, cobertura e calibração.</summary>
[ApiController]
[Route("api/v1/dados")]
public class DadosController(IDadosEstadoService service) : ControllerBase
{
    [Authorize(Policy = Politicas.PodeVerCarteira)]
    [HttpGet("estado")]
    public async Task<ActionResult<DadosEstadoResponse>> Estado(CancellationToken ct) => Ok(await service.EstadoAsync(ct));
}

/// <summary>Qualidade dos dados (fecho dos dados, D3): resumo, conflitos entre pacotes e reavaliação.</summary>
[ApiController]
[Route("api/v1/qualidade")]
public class QualidadeController(IQualidadeDadosService service) : ControllerBase
{
    /// <summary>Observações por estado (Valida, Suspeita, Rejeitada), conflitos pendentes, saúde de cada fonte e estações com problemas.</summary>
    [Authorize(Policy = Politicas.PodeVerCarteira)]
    [HttpGet("resumo")]
    public async Task<ActionResult<QualidadeResumoResponse>> Resumo(CancellationToken ct) => Ok(await service.ResumoAsync(ct));

    /// <summary>Conflitos entre pacotes (mesma estação e data, valores diferentes). Por omissão, todos; ?estado=Pendente.</summary>
    [Authorize(Policy = Politicas.PodeVerCarteira)]
    [HttpGet("conflitos")]
    public async Task<ActionResult<IReadOnlyList<ConflitoObservacaoResponse>>> Conflitos([FromQuery] EstadoConflitoObservacao? estado, CancellationToken ct) =>
        Ok(await service.ConflitosAsync(estado, ct));

    /// <summary>O Gestor escolhe o valor gravado, o novo, ou rejeita os dois (com motivo). Pede o recálculo das pêntadas.</summary>
    [Authorize(Policy = Politicas.PodeHomologar)]
    [HttpPost("conflitos/{id:guid}/resolver")]
    public async Task<ActionResult<ConflitoObservacaoResponse>> Resolver(Guid id, ResolverConflitoRequest request, CancellationToken ct) =>
        Ok(await service.ResolverConflitoAsync(id, request, ct));

    /// <summary>Volta a aplicar as regras de qualidade (em segundo plano; depois recalcula pêntadas e climatologia). 202 com o trabalho.</summary>
    [Authorize(Policy = Politicas.PodeCarregarDados)]
    [HttpPost("avaliar")]
    public async Task<ActionResult<TrabalhoResponse>> Avaliar(AvaliarQualidadeRequest request, [FromServices] ITrabalhoService trabalhos, CancellationToken ct)
    {
        var (t, _) = await trabalhos.EnfileirarAsync(TipoTrabalho.AvaliarQualidade, new EntradaRecalculo(request.FonteDadosId, request.LocalObservacaoId),
            null, ct);
        return Accepted($"/api/v1/trabalhos/{t.Id}", t);
    }
}
