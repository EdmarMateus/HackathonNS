using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Interfaces;
using CadeLabs.Domain.Exceptions;
using Microsoft.AspNetCore.Mvc;

namespace CadeLabs.Api.Controllers;

[ApiController]
[Route("api/v1/observacoes")]
public class ObservacoesController(IObservacaoService service) : ControllerBase
{
    /// <summary>
    /// Importa observações de chuva (CSV observacao_v1: fonte,local,inicio,fim,mm,versao). Aceita multipart/form-data
    /// (campo "ficheiro") ou o CSV no corpo (text/csv). Repetir o mesmo ficheiro não duplica; célula mm vazia fica em falta.
    /// </summary>
    [HttpPost("importar")]
    [Consumes("multipart/form-data", "text/csv", "text/plain")]
    [RequestSizeLimit(20 * 1024 * 1024)]
    public async Task<ActionResult<IngestaoObservacoesResponse>> Importar(CancellationToken ct)
    {
        string nome;
        byte[] conteudo;
        if (Request.HasFormContentType)
        {
            var form = await Request.ReadFormAsync(ct);
            var ficheiro = form.Files.GetFile("ficheiro") ?? form.Files.FirstOrDefault()
                ?? throw new ValidacaoException("FICHEIRO_EM_FALTA", "ficheiro", "Envie o CSV no campo \"ficheiro\".");
            nome = ficheiro.FileName;
            using var ms = new MemoryStream();
            await ficheiro.CopyToAsync(ms, ct);
            conteudo = ms.ToArray();
        }
        else
        {
            nome = "observacoes.csv";
            using var ms = new MemoryStream();
            await Request.Body.CopyToAsync(ms, ct);
            conteudo = ms.ToArray();
        }
        return Ok(await service.ImportarCsvAsync(nome, conteudo, ct));
    }

    /// <summary>Observações de um local entre inicio e fim (AAAA-MM-DD, máximo 366 dias), de todas as fontes.</summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ObservacaoPrecipitacaoResponse>>> List(
        [FromQuery] Guid? localId, [FromQuery] DateOnly? inicio, [FromQuery] DateOnly? fim, CancellationToken ct)
    {
        var erros = new Dictionary<string, string[]>();
        if (localId is null) erros["localId"] = ["CAMPO_OBRIGATORIO: Indique o localId."];
        if (inicio is null) erros["inicio"] = ["CAMPO_OBRIGATORIO: Indique o início (AAAA-MM-DD)."];
        if (fim is null) erros["fim"] = ["CAMPO_OBRIGATORIO: Indique o fim (AAAA-MM-DD)."];
        if (erros.Count > 0) throw new ValidacaoException("PARAMETROS_EM_FALTA", "Faltam parâmetros.", erros);
        return Ok(await service.ListAsync(localId!.Value, inicio!.Value, fim!.Value, ct));
    }
}
