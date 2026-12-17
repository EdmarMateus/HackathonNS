using CadeLabs.Api.Seguranca;
using CadeLabs.Application.Configuracao;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Interfaces;
using CadeLabs.Domain.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace CadeLabs.Api.Controllers;

/// <summary>
/// Pacotes de ficheiros (uma pasta por província, um CSV por estação): um lote por ficheiro, validados e aceites por trabalho.
/// TODO(P1f): GET /api/v1/estacoes?provincia&amp;estado, GET /api/v1/estacoes/{id}/serie, GET /api/v1/estacoes/{id}/qualidade e
/// PUT /api/v1/estacoes/{id}/estado (validar, suspender, fundir com motivo). Hoje: GET/PUT /api/v1/locais (P1d) e o relatório de cada lote.
/// </summary>
[ApiController]
[Route("api/v1")]
public class PacotesController(IPacoteImportacaoService service, OpcoesUploads uploads) : ControllerBase
{
    /// <summary>
    /// Recebe um .zip (pastas = províncias) ou vários ficheiros em multipart (o nome de cada um pode trazer a pasta, ex.: "Huila/Mapunda.csv").
    /// Cria um lote por ficheiro e enfileira a validação (progresso em GET /api/v1/pacotes/{id}/resumo). O mesmo pacote devolve o mesmo (200).
    /// </summary>
    [Authorize(Policy = Politicas.PodeCarregarDados)]
    [EnableRateLimiting(Politicas.LimiteUploads)]
    [CadeLabs.Api.Importacao.ImportacaoEmMassa]
    [HttpPost("lotes/pacote")]
    [DisableRequestSizeLimit] // o limite é OpcoesUploads.MaxBytes, verificado abaixo
    public async Task<ActionResult<PacoteResponse>> Receber([FromQuery] Guid? fonteId, [FromQuery] string? nome, CancellationToken ct)
    {
        var ficheiros = new List<FicheiroRecebidoPacote>();
        long total = 0;
        if (Request.HasFormContentType)
        {
            var form = await Request.ReadFormAsync(ct);
            if (fonteId is null && Guid.TryParse(form["fonteId"].ToString(), out var f)) fonteId = f;
            foreach (var ficheiro in form.Files)
            {
                total += ficheiro.Length;
                if (total > uploads.MaxBytes)
                    throw new ValidacaoException("FICHEIRO_GRANDE_DEMAIS", "ficheiros", $"O pacote passa o máximo de {uploads.MaxBytes} bytes.");
                using var ms = new MemoryStream();
                await ficheiro.CopyToAsync(ms, ct);
                ficheiros.Add(new FicheiroRecebidoPacote(ficheiro.FileName, ms.ToArray()));
            }
            nome ??= form.Files.Count == 1 ? form.Files[0].FileName : null;
        }
        else
        {
            using var ms = new MemoryStream();
            await Request.Body.CopyToAsync(ms, ct);
            if (ms.Length > uploads.MaxBytes)
                throw new ValidacaoException("FICHEIRO_GRANDE_DEMAIS", "ficheiros", $"O pacote passa o máximo de {uploads.MaxBytes} bytes.");
            ficheiros.Add(new FicheiroRecebidoPacote(nome ?? "pacote.zip", ms.ToArray()));
        }
        if (ficheiros.Count == 0)
            throw new ValidacaoException("FICHEIRO_EM_FALTA", "ficheiros", "Envie um .zip ou os ficheiros CSV (multipart).");
        var pacote = await service.ReceberAsync(nome ?? "pacote", ficheiros, fonteId, ct);
        return pacote.Novo ? StatusCode(StatusCodes.Status201Created, pacote) : Ok(pacote);
    }

    /// <summary>Resumo do pacote: por estação o período, a completude, os zeros suspeitos e os alertas; possíveis duplicados; progresso do trabalho.</summary>
    [Authorize(Policy = Politicas.PodeVerCarteira)]
    [CadeLabs.Api.Importacao.ImportacaoEmMassa]
    [HttpGet("pacotes/{id:guid}/resumo")]
    public async Task<ActionResult<PacoteResponse>> Resumo(Guid id, CancellationToken ct) => Ok(await service.ResumoAsync(id, ct));

    /// <summary>Aceita só os ficheiros validados (por trabalho); os com erro ficam em quarentena e não bloqueiam os outros.</summary>
    [Authorize(Policy = Politicas.PodeCarregarDados)]
    [CadeLabs.Api.Importacao.ImportacaoEmMassa]
    [HttpPost("pacotes/{id:guid}/aceitar")]
    public async Task<ActionResult<PacoteResponse>> Aceitar(Guid id, CancellationToken ct) =>
        StatusCode(StatusCodes.Status202Accepted, await service.AceitarAsync(id, ct));
}
