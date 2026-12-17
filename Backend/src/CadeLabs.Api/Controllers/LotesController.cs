using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Authorization;
using CadeLabs.Api.Seguranca;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Interfaces;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using Microsoft.AspNetCore.Mvc;

namespace CadeLabs.Api.Controllers;

/// <summary>Onboarding de uma fonte nova: lotes de dados recebidos como estão, em quarentena até serem validados e aceites.</summary>
[ApiController]
[Route("api/v1")]
public class LotesController(IOnboardingFonteService service) : ControllerBase
{
    /// <summary>
    /// Recebe um ficheiro bruto de uma fonte (multipart "ficheiro" ou o corpo, com ?fonteId=...&amp;nome=...). Guarda o original
    /// imutável com hash e cria o lote EmQuarentena. O mesmo ficheiro para a mesma fonte devolve o mesmo lote (200 em vez de 201).
    /// </summary>
    [Authorize(Policy = Politicas.PodeCarregarDados)]
    [EnableRateLimiting(Politicas.LimiteUploads)]
    [HttpPost("lotes")]
    [RequestSizeLimit(30 * 1024 * 1024)]
    public async Task<ActionResult<LoteResponse>> Receber([FromQuery] Guid? fonteId, [FromQuery] string? nome, CancellationToken ct)
    {
        Guid? fonte = fonteId;
        if (fonte is null && Request.HasFormContentType)
        {
            var form = await Request.ReadFormAsync(ct);
            if (Guid.TryParse(form["fonteId"].ToString(), out var f)) fonte = f;
        }
        if (fonte is null)
            throw new ValidacaoException("CAMPO_OBRIGATORIO", "fonteId", "Indique a fonte (fonteId). Uma fonte nova cria-se com POST /api/v1/fontes.");
        var (nomeLido, conteudo) = await ObservacoesController.LerCorpoAsync(Request, ct);
        var lote = await service.ReceberAsync(fonte.Value, Request.HasFormContentType ? nomeLido : nome ?? nomeLido, conteudo, ct);
        return lote.Novo ? StatusCode(StatusCodes.Status201Created, lote) : Ok(lote);
    }

    /// <summary>Lotes recebidos (filtro opcional ?fonteId=), mais recentes primeiro.</summary>
    [Authorize(Policy = Politicas.PodeVerCarteira)]
    [HttpGet("lotes")]
    public async Task<ActionResult<IReadOnlyList<LoteResponse>>> List([FromQuery] Guid? fonteId, CancellationToken ct) =>
        Ok(await service.ListLotesAsync(fonteId, ct));

    /// <summary>Um lote, com o último relatório (inspecção, validação ou aceitação).</summary>
    [Authorize(Policy = Politicas.PodeVerCarteira)]
    [HttpGet("lotes/{id:guid}")]
    public async Task<ActionResult<LoteResponse>> Get(Guid id, CancellationToken ct) => Ok(await service.GetLoteAsync(id, ct));

    /// <summary>
    /// Mostra o que foi encontrado: formato, colunas prováveis, intervalo de datas, locais, unidade provável, códigos de falta
    /// suspeitos, duplicados, saltos e valores impossíveis. Propõe um mapeamento Rascunho (nova versão) e a lista do que falta confirmar.
    /// </summary>
    [Authorize(Policy = Politicas.PodeCarregarDados)]
    [HttpPost("lotes/{id:guid}/inspeccionar")]
    public async Task<ActionResult<InspeccaoLoteResponse>> Inspeccionar(Guid id, CancellationToken ct) =>
        Ok(await service.InspeccionarAsync(id, ct));

    /// <summary>Aplica o mapeamento (?mapeamentoId=, por defeito o mais recente da fonte) em seco: devolve o relatório sem escrever observações.</summary>
    [Authorize(Policy = Politicas.PodeCarregarDados)]
    [HttpPost("lotes/{id:guid}/validar")]
    public async Task<ActionResult<ValidacaoLoteResponse>> Validar(Guid id, [FromQuery] Guid? mapeamentoId, CancellationToken ct) =>
        Ok(await service.ValidarAsync(id, mapeamentoId, ct));

    /// <summary>Escreve as observações (contrato observacao_v1) ligadas ao lote; a fonte fica em Sombra nas províncias dos seus locais.</summary>
    [Authorize(Policy = Politicas.PodeCarregarDados)]
    [HttpPost("lotes/{id:guid}/aceitar")]
    public async Task<ActionResult<AceitacaoLoteResponse>> Aceitar(Guid id, [FromQuery] Guid? mapeamentoId,
        [FromServices] CadeLabs.Application.Services.IImportacaoFicheiroService ficheiros, CancellationToken ct)
    {
        // Lotes do formulário (POST /ficheiros-dados): a resposta acrescenta trabalhoId e a cobertura da província (antes e depois).
        var antes = await ficheiros.CoberturaDoLoteAsync(id, ct);
        return Ok(await ficheiros.AposAceitarAsync(await service.AceitarAsync(id, mapeamentoId, ct), antes, ct));
    }

    /// <summary>Apaga só as observações deste lote. Ex.: { "motivo": "Unidade errada: eram polegadas." }. Fica na auditoria.</summary>
    [Authorize(Policy = Politicas.PodeCarregarDados)]
    [HttpPost("lotes/{id:guid}/reverter")]
    public async Task<ActionResult<LoteResponse>> Reverter(Guid id, MotivoRequest request, CancellationToken ct) =>
        Ok(await service.ReverterAsync(id, request, ct));

    /// <summary>Rejeita um lote que não foi aceite (o original continua guardado). Motivo obrigatório.</summary>
    [Authorize(Policy = Politicas.PodeCarregarDados)]
    [HttpPost("lotes/{id:guid}/rejeitar")]
    public async Task<ActionResult<LoteResponse>> Rejeitar(Guid id, MotivoRequest request, CancellationToken ct) =>
        Ok(await service.RejeitarAsync(id, request, ct));

    /// <summary>Um mapeamento (versão), com a configuração completa.</summary>
    [Authorize(Policy = Politicas.PodeVerCarteira)]
    [HttpGet("mapeamentos/{id:guid}")]
    public async Task<ActionResult<MapeamentoResponse>> GetMapeamento(Guid id, CancellationToken ct) =>
        Ok(await service.GetMapeamentoAsync(id, ct));

    /// <summary>Versões de mapeamento de uma fonte (?fonteId=), da mais antiga para a mais recente.</summary>
    [Authorize(Policy = Politicas.PodeVerCarteira)]
    [HttpGet("mapeamentos")]
    public async Task<ActionResult<IReadOnlyList<MapeamentoResponse>>> ListMapeamentos([FromQuery] Guid? fonteId, CancellationToken ct) =>
        fonteId is null
            ? throw new ValidacaoException("CAMPO_OBRIGATORIO", "fonteId", "Indique a fonte (fonteId).")
            : Ok(await service.ListMapeamentosAsync(fonteId.Value, ct));

    /// <summary>
    /// Corrige um mapeamento: cria a versão seguinte (a anterior não muda). Ex.: { "config": { "unidade": "polegadas",
    /// "codigosEmFalta": ["-9999", ""], ... }, "motivo": "Confirmado com a fonte: polegadas." }.
    /// </summary>
    [Authorize(Policy = Politicas.PodeConfigurar)]
    [HttpPut("mapeamentos/{id:guid}")]
    public async Task<ActionResult<MapeamentoResponse>> CorrigirMapeamento(Guid id, CorrigirMapeamentoRequest request, CancellationToken ct) =>
        StatusCode(StatusCodes.Status201Created, await service.CorrigirMapeamentoAsync(id, request, ct));

    /// <summary>Locais de observação (estações e células). Filtro ?estado=PorValidar para as estações novas por confirmar.</summary>
    [Authorize(Policy = Politicas.PodeVerCarteira)]
    [HttpGet("locais-observacao")]
    public async Task<ActionResult<IReadOnlyList<LocalObservacaoResponse>>> Locais([FromQuery] EstadoLocalObservacao? estado, CancellationToken ct) =>
        Ok(await service.ListLocaisAsync(estado, ct));

    /// <summary>Confirma uma estação nova (Por validar → Validado). Coordenadas e província opcionais, se forem corrigidas. Motivo obrigatório.</summary>
    [Authorize(Policy = Politicas.PodeCarregarDados)]
    [HttpPost("locais-observacao/{id:guid}/confirmar")]
    public async Task<ActionResult<LocalObservacaoResponse>> ConfirmarLocal(Guid id, ConfirmarLocalRequest request, CancellationToken ct) =>
        Ok(await service.ConfirmarLocalAsync(id, request, ct));
}
