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
    /// Importa observações no contrato observacao_v1: JSON { "contrato": "observacao_v1", "observacoes": [...] } (application/json)
    /// ou CSV com o cabeçalho do contrato (multipart/form-data no campo "ficheiro", ou text/csv no corpo).
    /// Cada observação é validada contra Backend/docs/contratos/observacao_v1.json. Repetir não duplica; milimetros null fica em falta.
    /// </summary>
    [HttpPost("importar")]
    [Consumes("multipart/form-data", "text/csv", "text/plain", "application/json")]
    [RequestSizeLimit(20 * 1024 * 1024)]
    public async Task<ActionResult<IngestaoObservacoesResponse>> Importar(CancellationToken ct)
    {
        var (nome, conteudo) = await LerCorpoAsync(Request, ct);
        return Ok(await service.ImportarAsync(nome, conteudo, ct));
    }

    /// <summary>Ficheiro do pedido: campo "ficheiro" de um multipart ou o corpo inteiro.</summary>
    internal static async Task<(string Nome, byte[] Conteudo)> LerCorpoAsync(HttpRequest request, CancellationToken ct)
    {
        using var ms = new MemoryStream();
        if (request.HasFormContentType)
        {
            var form = await request.ReadFormAsync(ct);
            var ficheiro = form.Files.GetFile("ficheiro") ?? form.Files.FirstOrDefault()
                ?? throw new ValidacaoException("FICHEIRO_EM_FALTA", "ficheiro", "Envie o ficheiro no campo \"ficheiro\".");
            await ficheiro.CopyToAsync(ms, ct);
            return (ficheiro.FileName, ms.ToArray());
        }
        await request.Body.CopyToAsync(ms, ct);
        var json = request.ContentType?.Contains("json", StringComparison.OrdinalIgnoreCase) == true;
        return (json ? "observacoes.json" : "observacoes.csv", ms.ToArray());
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
