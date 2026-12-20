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
public class DadosController(IDadosEstadoService service, IFontesDeDadosService fontes) : ControllerBase
{
    [Authorize(Policy = Politicas.PodeVerCarteira)]
    [HttpGet("estado")]
    public async Task<ActionResult<DadosEstadoResponse>> Estado(CancellationToken ct) => Ok(await service.EstadoAsync(ct));

    /// <summary>Fontes de dados, só leitura: estações do INAMET, camadas do GGPN e estado do CHIRPS e do ERA5/Copernicus.</summary>
    [Authorize(Policy = Politicas.PodeVerCarteira)]
    [HttpGet("fontes")]
    public async Task<ActionResult<FontesDeDadosResponse>> Fontes(CancellationToken ct) => Ok(await fontes.ListAsync(ct));

    /// <summary>INAMET × CHIRPS numa estação: chuva acumulada do período da cultura em cada ano e diferença de perda esperada.</summary>
    [Authorize(Policy = Politicas.PodeVerCarteira)]
    [HttpGet("fontes/inamet-chirps")]
    public async Task<ActionResult<InametChirpsResponse>> InametChirps([FromQuery] string estacao, [FromQuery] Cultura cultura = Cultura.Milho, CancellationToken ct = default) =>
        Ok(await fontes.CompararAsync(estacao, cultura, ct));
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
