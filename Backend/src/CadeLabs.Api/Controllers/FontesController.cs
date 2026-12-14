using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Authorization;
using CadeLabs.Api.Seguranca;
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
    /// <summary>
    /// Regista uma fonte nova (ex.: entregue no evento). Entra em Quarentena e em papel Sombra: os lotes são recebidos,
    /// inspeccionados e validados antes de a fonte poder ser comparada; só decide depois do gate de homologação.
    /// Ex.: { "codigo": "INAMET-EVENTO", "nome": "INAMET, entrega do evento", "tipo": "Estacao", "licenca": "..." }.
    /// </summary>
    [Authorize(Policy = Politicas.PodeConfigurar)]
    [HttpPost("fontes")]
    public async Task<ActionResult<FonteResponse>> Criar(CriarFonteRequest request, CancellationToken ct) =>
        StatusCode(StatusCodes.Status201Created, await service.CriarAsync(request, ct));

    /// <summary>
    /// Calcula e grava a margem de erro da fonte numa região contra outra fonte (estações INAMET: erro; outra fonte
    /// estimada: discordância). A linha fica Proposta e é a que o gate de homologação lê.
    /// Ex.: /fontes/{id}/margens?contra={inametId}&amp;regiao=CentroSul&amp;inicio=2025-10-01&amp;fim=2026-03-31.
    /// </summary>
    [Authorize(Policy = Politicas.PodeConfigurar)]
    [HttpPost("fontes/{id:guid}/margens")]
    public async Task<ActionResult<MargemErroFonteResponse>> CalcularMargem(Guid id, [FromQuery] Guid? contra, [FromQuery] RegiaoClimatica? regiao,
        [FromQuery] DateOnly? inicio, [FromQuery] DateOnly? fim, CancellationToken ct)
    {
        var erros = new Dictionary<string, string[]>();
        if (contra is null) erros["contra"] = ["CAMPO_OBRIGATORIO: Indique a fonte de referência (contra)."];
        if (regiao is null) erros["regiao"] = ["CAMPO_OBRIGATORIO: Indique a região (ex.: CentroSul)."];
        if (inicio is null) erros["inicio"] = ["CAMPO_OBRIGATORIO: Indique o início (AAAA-MM-DD)."];
        if (fim is null) erros["fim"] = ["CAMPO_OBRIGATORIO: Indique o fim (AAAA-MM-DD)."];
        if (erros.Count > 0) throw new ValidacaoException("PARAMETROS_EM_FALTA", "Faltam parâmetros.", erros);
        return StatusCode(StatusCodes.Status201Created, await service.CalcularMargemAsync(id, contra!.Value, regiao!.Value, inicio!.Value, fim!.Value, ct));
    }

    /// <summary>Margens de erro gravadas para a fonte (mais recentes primeiro).</summary>
    [Authorize(Policy = Politicas.PodeVerCarteira)]
    [HttpGet("fontes/{id:guid}/margens")]
    public async Task<ActionResult<IReadOnlyList<MargemErroFonteResponse>>> Margens(Guid id, CancellationToken ct) =>
        Ok(await service.ListMargensAsync(id, ct));

    /// <summary>Fontes de dados de chuva, com papel, estado e se estão activas.</summary>
    [Authorize(Policy = Politicas.PodeVerCarteira)]
    [HttpGet("fontes")]
    public async Task<ActionResult<IReadOnlyList<FonteResponse>>> List(CancellationToken ct) =>
        Ok(await service.ListAsync(ct));

    /// <summary>Activa/desactiva uma fonte e muda o estado ou o papel. Ex.: { "activa": true, "estado": "Provisoria", "motivo": "..." }.</summary>
    [Authorize(Policy = Politicas.PodeHomologar)]
    [HttpPut("fontes/{id:guid}/estado")]
    public async Task<ActionResult<FonteResponse>> AlterarEstado(Guid id, AlterarEstadoFonteRequest request, CancellationToken ct) =>
        Ok(await service.AlterarEstadoAsync(id, request, ct));

    /// <summary>
    /// Lê a fonte com o seu adaptador (TipoAdapter + ConfigJson) e ingere o resultado. Adaptadores de ficheiro: envie o ficheiro
    /// (multipart "ficheiro" ou corpo). Adaptadores que vão buscar dados (ex.: FonteSimulada): ?localId=&amp;inicio=&amp;fim=.
    /// </summary>
    [Authorize(Policy = Politicas.PodeCarregarDados)]
    [EnableRateLimiting(Politicas.LimiteUploads)]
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
    [Authorize(Policy = Politicas.PodeVerCarteira)]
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
    [Authorize(Policy = Politicas.PodeVerCarteira)]
    [HttpGet("atribuicoes")]
    public async Task<ActionResult<IReadOnlyList<AtribuicaoFonteResponse>>> Atribuicoes(
        [FromQuery] RegiaoClimatica? regiao, [FromQuery] Provincia? provincia, CancellationToken ct) =>
        Ok(await service.ListAtribuicoesAsync(regiao, provincia, ct));

    /// <summary>
    /// Muda o papel de uma fonte numa província (Principal, Confirmacao, Contingencia, Sombra, Desactivada).
    /// Ex.: { "papel": "Sombra", "motivo": "..." }. O motivo é obrigatório e fica na auditoria com o antes e o depois.
    /// Sair de Sombra para Principal, Contingencia ou Confirmacao passa pelo gate de homologação: a margem gravada
    /// (margemErroFonteId ou a mais recente da região) tem de cumprir os critérios em parâmetros actuariais.
    /// </summary>
    [Authorize(Policy = Politicas.PodeConfigurar)]
    [HttpPut("atribuicoes/{id:guid}/papel")]
    public async Task<ActionResult<AtribuicaoFonteResponse>> AlterarPapel(Guid id, AlterarPapelAtribuicaoRequest request, CancellationToken ct) =>
        Ok(await service.AlterarPapelAtribuicaoAsync(id, request, ct));

    /// <summary>
    /// Chuva acumulada usada nas decisões, por pêntada, segundo os papéis das fontes na província (Principal e, se faltar,
    /// Contingência). Confirmação e Sombra só se comparam. Ex.: /consenso?provincia=Huila&amp;localId=...&amp;inicio=...&amp;fim=...
    /// </summary>
    [Authorize(Policy = Politicas.PodeVerCarteira)]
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
    [Authorize(Policy = Politicas.PodeVerCarteira)]
    [HttpGet("contratos/{nome}")]
    public ActionResult Contrato(string nome, [FromServices] IRegistoContratos contratos)
    {
        var contrato = contratos.Obter(nome);
        return Content(ContratoObservacaoV1.TextoEsquema(contrato.Nome), "application/schema+json");
    }
}
