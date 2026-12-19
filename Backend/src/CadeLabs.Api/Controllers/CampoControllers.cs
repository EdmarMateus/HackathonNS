using CadeLabs.Api.Infra;
using CadeLabs.Api.Seguranca;
using CadeLabs.Application.Configuracao;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Services;
using CadeLabs.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace CadeLabs.Api.Controllers;

/// <summary>
/// Bloco B: trabalho de campo da missão (visita, preparação, check-in, evidências, relatório com versões, revisão e contacto).
/// As escritas do Inspector aceitam Idempotency-Key (repetir devolve a mesma resposta; outro corpo com a mesma chave dá 409).
/// </summary>
[ApiController]
[Route("api/v1/missoes/{id:guid}")]
[Tags("Missoes")]
public class MissoesCampoController(IMissaoCampoService campo, IAnexoService anexos) : ControllerBase
{
    /// <summary>B1: o Inspector propõe a data da visita (reenviar a data pedida pelo agricultor confirma-a).</summary>
    [Authorize(Policy = Politicas.PodeExecutarMissoes)]
    [HttpPost("proposta-visita")]
    [Idempotente]
    public async Task<ActionResult<MissaoResponse>> ProporVisita(Guid id, ProporVisitaRequest request, CancellationToken ct) =>
        Ok(await campo.ProporVisitaAsync(id, request, ct));

    /// <summary>B1: o agricultor (ou o staff por ele) aceita, pede outra data ou recusa. Missão de outro agricultor: 404.</summary>
    [Authorize(Policy = Politicas.PodeVerDadosProprios)]
    [HttpPost("visita/responder")]
    [Idempotente]
    public async Task<ActionResult<MissaoResponse>> ResponderVisita(Guid id, ResponderVisitaRequest request, CancellationToken ct) =>
        Ok(await campo.ResponderVisitaAsync(id, request, ct));

    /// <summary>B2: preparação da visita (lista de verificação e notas).</summary>
    [Authorize(Policy = Politicas.PodeExecutarMissoes)]
    [HttpPost("preparacao")]
    [Idempotente]
    public async Task<ActionResult<MissaoResponse>> Preparar(Guid id, PreparacaoVisitaRequest request, CancellationToken ct) =>
        Ok(await campo.PrepararAsync(id, request, ct));

    /// <summary>B2: check-in com a posição; mede a distância à fazenda e avisa fora do raio (Campo:RaioCheckInMetros, 500 m).
    /// Inicia a missão se ainda estava Atribuida.</summary>
    [Authorize(Policy = Politicas.PodeExecutarMissoes)]
    [HttpPost("check-in")]
    [Idempotente]
    public async Task<ActionResult<CheckInResponse>> CheckIn(Guid id, CheckInRequest request, CancellationToken ct) =>
        Ok(await campo.CheckInAsync(id, request, ct));

    /// <summary>A visita não se pôde fazer (ausência, acesso, segurança): avisa a equipa e o agricultor; a data tem de ser marcada de novo.</summary>
    [Authorize(Policy = Politicas.PodeExecutarMissoes)]
    [HttpPost("impedimento")]
    [Idempotente]
    public async Task<ActionResult<MissaoResponse>> Impedimento(Guid id, ImpedimentoVisitaRequest request, CancellationToken ct) =>
        Ok(await campo.RegistarImpedimentoAsync(id, request, ct));

    /// <summary>B3: carrega uma evidência (multipart: ficheiro, legenda, capturadoEm, latitude, longitude). JPG, PNG ou WebP pelo
    /// conteúdo, até Campo:AnexoMaxBytes (2 MB) e Campo:AnexosMaxPorRecurso (6). O mesmo ficheiro devolve o existente (200).</summary>
    [Authorize(Policy = Politicas.PodeExecutarMissoes)]
    [HttpPost("evidencias")]
    [RequestSizeLimit(LeitorAnexos.LimitePedido)]
    [RequestFormLimits(MultipartBodyLengthLimit = LeitorAnexos.LimitePedido, ValueCountLimit = 16, ValueLengthLimit = 1024)]
    [EnableRateLimiting(Politicas.LimiteUploads)]
    [Idempotente]
    [ProducesResponseType(typeof(AnexoResponse), 201)]
    public async Task<ActionResult<AnexoResponse>> CarregarEvidencia(Guid id, [FromServices] OpcoesCampo opcoes, CancellationToken ct)
    {
        var anexo = await anexos.CarregarAsync(DonoAnexo.Missao, id, await LeitorAnexos.LerAsync(Request, opcoes, ct), ct);
        return anexo.Duplicado ? Ok(anexo) : StatusCode(201, anexo);
    }

    [Authorize(Policy = Politicas.PodeVerMissoes)]
    [HttpGet("evidencias")]
    public async Task<ActionResult<IReadOnlyList<AnexoResponse>>> Evidencias(Guid id, CancellationToken ct) =>
        Ok(await anexos.ListAsync(DonoAnexo.Missao, id, ct));

    /// <summary>B3: os bytes da evidência, com o tipo reconhecido no carregamento e X-Content-Type-Options: nosniff.</summary>
    [Authorize(Policy = Politicas.PodeVerMissoes)]
    [HttpGet("evidencias/{anexoId:guid}/conteudo")]
    public async Task<IActionResult> ConteudoEvidencia(Guid id, Guid anexoId, CancellationToken ct)
    {
        var c = await anexos.ConteudoAsync(DonoAnexo.Missao, id, anexoId, ct);
        LeitorAnexos.Cabecalhos(Response);
        return File(c.Conteudo, c.TipoConteudo);
    }

    /// <summary>B3: remove uma evidência (só o Inspector da missão e até o relatório ser enviado).</summary>
    [Authorize(Policy = Politicas.PodeExecutarMissoes)]
    [HttpDelete("evidencias/{anexoId:guid}")]
    public async Task<IActionResult> RemoverEvidencia(Guid id, Guid anexoId, CancellationToken ct)
    {
        await anexos.RemoverAsync(DonoAnexo.Missao, id, anexoId, ct);
        return NoContent();
    }

    /// <summary>B4: relatório (rascunho para o Inspector, versões enviadas e revisões).</summary>
    [Authorize(Policy = Politicas.PodeVerMissoes)]
    [HttpGet("relatorio")]
    public async Task<ActionResult<RelatorioMissaoV2Response>> Relatorio(Guid id, CancellationToken ct) => Ok(await campo.RelatorioAsync(id, ct));

    /// <summary>B4: guarda o rascunho do relatório (até ser enviado, ou de novo depois de um pedido de complemento).</summary>
    [Authorize(Policy = Politicas.PodeExecutarMissoes)]
    [HttpPut("relatorio")]
    [Idempotente]
    public async Task<ActionResult<RelatorioMissaoV2Response>> GuardarRelatorio(Guid id, RelatorioMissaoV2Request request, CancellationToken ct) =>
        Ok(await campo.GuardarRelatorioAsync(id, request, ct));

    /// <summary>B4: envia o rascunho como nova versão (1, 2, …) e conclui a missão.</summary>
    [Authorize(Policy = Politicas.PodeExecutarMissoes)]
    [HttpPost("relatorio/enviar")]
    [Idempotente]
    public async Task<ActionResult<RelatorioMissaoV2Response>> EnviarRelatorio(Guid id, CancellationToken ct) =>
        Ok(await campo.EnviarRelatorioAsync(id, ct));

    [Authorize(Policy = Politicas.PodeVerMissoes)]
    [HttpGet("relatorio/versoes")]
    public async Task<ActionResult<IReadOnlyList<RelatorioVersaoResponse>>> Versoes(Guid id, CancellationToken ct) =>
        Ok((await campo.RelatorioAsync(id, ct)).Versoes);

    /// <summary>B4: revisão do relatório enviado: Aprovar ou PedirComplemento (com texto). Gestor e Operador.</summary>
    [Authorize(Policy = Politicas.PodeGerirMissoes)]
    [HttpPost("relatorio/revisao")]
    public async Task<ActionResult<RelatorioMissaoV2Response>> Rever(Guid id, RevisaoRelatorioRequest request, CancellationToken ct) =>
        Ok(await campo.ReverRelatorioAsync(id, request, ct));

    [Authorize(Policy = Politicas.PodeVerMissoes)]
    [HttpGet("complementos")]
    public async Task<ActionResult<IReadOnlyList<ComplementoMissaoResponse>>> Complementos(Guid id, CancellationToken ct) =>
        Ok((await campo.RelatorioAsync(id, ct)).Complementos);

    /// <summary>B6: telefone completo do agricultor, só ao Inspector da missão enquanto Atribuida ou EmCurso (403 CONTACTO_INDISPONIVEL
    /// depois). Cada consulta fica na auditoria. Nunca o NIF.</summary>
    [Authorize(Policy = Politicas.PodeExecutarMissoes)]
    [HttpGet("contacto")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<ActionResult<ContactoMissaoResponse>> Contacto(Guid id, CancellationToken ct) => Ok(await campo.ContactoAsync(id, ct));
}

/// <summary>B3: anexos de um caso (agricultor dono ou staff; mesmas regras de tipo e tamanho das evidências).</summary>
[ApiController]
[Route("api/v1/casos/{id:guid}/anexos")]
[Tags("Casos")]
public class CasosAnexosController(IAnexoService anexos) : ControllerBase
{
    [Authorize(Policy = Politicas.PodeVerDadosProprios)]
    [HttpPost]
    [RequestSizeLimit(LeitorAnexos.LimitePedido)]
    [RequestFormLimits(MultipartBodyLengthLimit = LeitorAnexos.LimitePedido, ValueCountLimit = 16, ValueLengthLimit = 1024)]
    [EnableRateLimiting(Politicas.LimiteUploads)]
    [Idempotente]
    [ProducesResponseType(typeof(AnexoResponse), 201)]
    public async Task<ActionResult<AnexoResponse>> Carregar(Guid id, [FromServices] OpcoesCampo opcoes, CancellationToken ct)
    {
        var anexo = await anexos.CarregarAsync(DonoAnexo.Caso, id, await LeitorAnexos.LerAsync(Request, opcoes, ct), ct);
        return anexo.Duplicado ? Ok(anexo) : StatusCode(201, anexo);
    }

    [Authorize(Policy = Politicas.PodeVerDadosProprios)]
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<AnexoResponse>>> List(Guid id, CancellationToken ct) => Ok(await anexos.ListAsync(DonoAnexo.Caso, id, ct));

    [Authorize(Policy = Politicas.PodeVerDadosProprios)]
    [HttpGet("{anexoId:guid}/conteudo")]
    public async Task<IActionResult> Conteudo(Guid id, Guid anexoId, CancellationToken ct)
    {
        var c = await anexos.ConteudoAsync(DonoAnexo.Caso, id, anexoId, ct);
        LeitorAnexos.Cabecalhos(Response);
        return File(c.Conteudo, c.TipoConteudo);
    }

    [Authorize(Policy = Politicas.PodeVerDadosProprios)]
    [HttpDelete("{anexoId:guid}")]
    public async Task<IActionResult> Remover(Guid id, Guid anexoId, CancellationToken ct)
    {
        await anexos.RemoverAsync(DonoAnexo.Caso, id, anexoId, ct);
        return NoContent();
    }
}

/// <summary>B5: estado da sincronização do Inspector (o lote ficou adiado: cada escrita já aceita Idempotency-Key).</summary>
[ApiController]
[Route("api/v1/sincronizacao")]
public class SincronizacaoController(IMissaoCampoService campo) : ControllerBase
{
    [Authorize(Policy = Politicas.PodeExecutarMissoes)]
    [HttpGet("estado")]
    public async Task<ActionResult<SincronizacaoEstadoResponse>> Estado(CancellationToken ct) => Ok(await campo.SincronizacaoAsync(ct));
}
