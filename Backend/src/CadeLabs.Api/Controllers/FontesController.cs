using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Contratos;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using Microsoft.AspNetCore.Mvc;

namespace CadeLabs.Api.Controllers;

[ApiController]
[Route("api/v1")]
public class FontesController(IFonteDadosService service, IObservacaoService observacoes, IConsensoService consenso) : ControllerBase
{
    /// <summary>Fontes de dados de chuva, com papel, estado e se estão activas.</summary>
    [HttpGet("fontes")]
    public async Task<ActionResult<IReadOnlyList<FonteResponse>>> List(CancellationToken ct) =>
        Ok(await service.ListAsync(ct));

    /// <summary>Activa/desactiva uma fonte e muda o estado ou o papel. Ex.: { "activa": true, "estado": "Provisoria", "motivo": "..." }.</summary>
    [HttpPut("fontes/{id:guid}/estado")]
    public async Task<ActionResult<FonteResponse>> AlterarEstado(Guid id, AlterarEstadoFonteRequest request, CancellationToken ct) =>
        Ok(await service.AlterarEstadoAsync(id, request, ct));

    /// <summary>
    /// Lê a fonte com o seu adaptador (TipoAdapter + ConfigJson) e ingere o resultado. Adaptadores de ficheiro: envie o ficheiro
    /// (multipart "ficheiro" ou corpo). Adaptadores que vão buscar dados (ex.: FonteSimulada): ?localId=&amp;inicio=&amp;fim=.
    /// </summary>
    [HttpPost("fontes/{id:guid}/ingerir")]
    [RequestSizeLimit(20 * 1024 * 1024)]
    public async Task<ActionResult<IngestaoObservacoesResponse>> Ingerir(Guid id, [FromQuery] Guid? localId,
        [FromQuery] DateOnly? inicio, [FromQuery] DateOnly? fim, CancellationToken ct)
    {
        var (nome, conteudo) = Request.ContentLength is > 0 || Request.HasFormContentType
            ? await ObservacoesController.LerCorpoAsync(Request, ct)
            : (null as string, null as byte[]);
        return Ok(await observacoes.IngerirDaFonteAsync(id, localId, inicio, fim, nome, conteudo, ct));
    }

    /// <summary>
    /// Compara duas fontes por pêntada nos locais da região: mm das duas, diferença (A − B), viés médio, correlação
    /// e pêntadas em falta. Ex.: /fontes/{id}/comparacao?contra={outraId}&amp;regiao=CentroSul&amp;inicio=2025-10-01&amp;fim=2026-03-31.
    /// </summary>
    [HttpGet("fontes/{id:guid}/comparacao")]
    public async Task<ActionResult<ComparacaoFontesResponse>> Comparacao(Guid id, [FromQuery] Guid? contra, [FromQuery] RegiaoClimatica? regiao,
        [FromQuery] DateOnly? inicio, [FromQuery] DateOnly? fim, CancellationToken ct)
    {
        var erros = new Dictionary<string, string[]>();
        if (contra is null) erros["contra"] = ["CAMPO_OBRIGATORIO: Indique a outra fonte (contra)."];
        if (regiao is null) erros["regiao"] = ["CAMPO_OBRIGATORIO: Indique a região (ex.: CentroSul)."];
        if (inicio is null) erros["inicio"] = ["CAMPO_OBRIGATORIO: Indique o início (AAAA-MM-DD)."];
        if (fim is null) erros["fim"] = ["CAMPO_OBRIGATORIO: Indique o fim (AAAA-MM-DD)."];
        if (erros.Count > 0) throw new ValidacaoException("PARAMETROS_EM_FALTA", "Faltam parâmetros.", erros);
        return Ok(await service.CompararAsync(id, contra!.Value, regiao!.Value, inicio!.Value, fim!.Value, ct));
    }

    /// <summary>Que fonte serve cada província, por papel e prioridade. Filtros: ?regiao=CentroSul&amp;provincia=Huila.</summary>
    [HttpGet("atribuicoes")]
    public async Task<ActionResult<IReadOnlyList<AtribuicaoFonteResponse>>> Atribuicoes(
        [FromQuery] RegiaoClimatica? regiao, [FromQuery] Provincia? provincia, CancellationToken ct) =>
        Ok(await service.ListAtribuicoesAsync(regiao, provincia, ct));

    /// <summary>
    /// Muda o papel de uma fonte numa província (Principal, Confirmacao, Contingencia, Sombra, Desactivada).
    /// Ex.: { "papel": "Sombra", "motivo": "..." }. O motivo é obrigatório e fica na auditoria com o antes e o depois.
    /// </summary>
    [HttpPut("atribuicoes/{id:guid}/papel")]
    public async Task<ActionResult<AtribuicaoFonteResponse>> AlterarPapel(Guid id, AlterarPapelAtribuicaoRequest request, CancellationToken ct) =>
        Ok(await service.AlterarPapelAtribuicaoAsync(id, request, ct));

    /// <summary>
    /// Chuva acumulada usada nas decisões, por pêntada, segundo os papéis das fontes na província (Principal e, se faltar,
    /// Contingência). Confirmação e Sombra só se comparam. Ex.: /consenso?provincia=Huila&amp;localId=...&amp;inicio=...&amp;fim=...
    /// </summary>
    [HttpGet("consenso")]
    public async Task<ActionResult<ConsensoResponse>> Consenso([FromQuery] Provincia? provincia, [FromQuery] Guid? localId,
        [FromQuery] DateOnly? inicio, [FromQuery] DateOnly? fim, CancellationToken ct)
    {
        var erros = new Dictionary<string, string[]>();
        if (provincia is null) erros["provincia"] = ["CAMPO_OBRIGATORIO: Indique a província (ex.: Huila)."];
        if (localId is null) erros["localId"] = ["CAMPO_OBRIGATORIO: Indique o localId."];
        if (inicio is null) erros["inicio"] = ["CAMPO_OBRIGATORIO: Indique o início (AAAA-MM-DD)."];
        if (fim is null) erros["fim"] = ["CAMPO_OBRIGATORIO: Indique o fim (AAAA-MM-DD)."];
        if (erros.Count > 0) throw new ValidacaoException("PARAMETROS_EM_FALTA", "Faltam parâmetros.", erros);
        return Ok(await consenso.CalcularAsync(provincia!.Value, localId!.Value, inicio!.Value, fim!.Value, ct));
    }

    /// <summary>Esquema JSON de um contrato de observação (ex.: observacao_v1), tal como está em Backend/docs/contratos.</summary>
    [HttpGet("contratos/{nome}")]
    public ActionResult Contrato(string nome, [FromServices] IRegistoContratos contratos)
    {
        var contrato = contratos.Obter(nome);
        return Content(ContratoObservacaoV1.TextoEsquema(contrato.Nome), "application/schema+json");
    }
}
