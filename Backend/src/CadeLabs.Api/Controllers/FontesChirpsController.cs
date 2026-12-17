using CadeLabs.Api.Seguranca;
using CadeLabs.Application.Auditoria;
using CadeLabs.Application.Configuracao;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Services;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace CadeLabs.Api.Controllers;

/// <summary>
/// CHIRPS (fecho dos dados, D6): importa o CSV gerado por tools/extrair_chuva.py (pêntadas nos pontos das estações e centróides das
/// zonas) pelo pipeline único. Só linhas da fonte CHIRPS; nada é gravado se alguma for de outra fonte. Papel por omissão: Sombra
/// (no modelo da NOSSA nunca decide pagamentos); o papel efectivo é o que estiver configurado em /fontes.
/// </summary>
[ApiController]
[Route("api/v1/fontes/chirps")]
public class FontesChirpsController(IObservacaoService observacoes, IFonteDadosRepository fontes, IAuditoriaService auditoria, IUnitOfWork unitOfWork)
    : ControllerBase
{
    [Authorize(Policy = Politicas.PodeCarregarDados)]
    [EnableRateLimiting(Politicas.LimiteUploads)]
    [HttpPost("importar")]
    [Consumes("multipart/form-data", "text/csv", "text/plain")]
    [RequestSizeLimit(20 * 1024 * 1024)]
    public async Task<ActionResult<IngestaoObservacoesResponse>> Importar([FromQuery] string? codigo, CancellationToken ct)
    {
        // Só as duas fontes CHIRPS (lista fechada): CHIRPS_PENTADAS (omissão, o que o extrair_chuva.py escreve) ou CHIRPS (diária).
        var alvo = string.IsNullOrWhiteSpace(codigo) ? FontesConhecidas.ChirpsPentadas : codigo.Trim().ToUpperInvariant();
        if (alvo is not (FontesConhecidas.ChirpsPentadas or FontesConhecidas.Chirps))
            throw new ValidacaoException("FONTE_NAO_CHIRPS", "codigo", "Só CHIRPS_PENTADAS ou CHIRPS.");
        var fonte = await fontes.GetByCodigoAsync(alvo, ct) ?? throw new NotFoundException($"A fonte {alvo} não está configurada.");
        var (nome, conteudo) = await ObservacoesController.LerCorpoAsync(Request, ct);
        var r = await observacoes.IngerirDaFonteAsync(fonte.Id, null, null, null, nome, conteudo, ct);
        await auditoria.RegistarAsync(AccoesAuditoria.ImportarChirps, EntidadesAuditoria.Observacao, null,
            $"CHIRPS \"{nome}\": {r.Lidas} lidas, {r.Gravadas} gravadas, {r.JaExistentes} já existiam. Origem dos dados: real (extraído offline).", ct);
        await unitOfWork.SaveChangesAsync(ct);
        return Ok(r);
    }
}
