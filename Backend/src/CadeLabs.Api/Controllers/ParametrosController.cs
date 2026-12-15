using System.Text;
using System.Text.Json;
using CadeLabs.Domain.Exceptions;
using Microsoft.AspNetCore.Authorization;
using CadeLabs.Api.Seguranca;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Interfaces;
using CadeLabs.Domain.Enums;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace CadeLabs.Api.Controllers;

/// <summary>
/// Parâmetros actuariais: cada número do produto com valor, estado, origem, justificação, incerteza e versões (P3a).
/// Alterar ou importar cria uma versão nova; as anteriores ficam para refazer cálculos antigos.
/// </summary>
[ApiController]
[Route("api/v1/parametros")]
public class ParametrosController(IParametroActuarialService service) : ControllerBase
{
    /// <summary>Lista, com filtros opcionais: ?estado=Ilustrativo&amp;escopo=Global.</summary>
    [Authorize(Policy = Politicas.PodeVerCarteira)]
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ParametroActuarialResponse>>> List(
        [FromQuery] EstadoParametro? estado, [FromQuery] EscopoParametro? escopo, CancellationToken ct) =>
        Ok(await service.ListAsync(estado, escopo, ct));

    /// <summary>O que ainda é Ilustrativo ou Provisório, com a pergunta a fazer à NOSSA (para o painel).</summary>
    // TODO(P12): gerar docs/justificacao-parametros.md a partir da base (tabela por parâmetro e esta lista de perguntas).
    [Authorize(Policy = Politicas.PodeVerCarteira)]
    [HttpGet("pendentes")]
    public async Task<ActionResult<IReadOnlyList<ParametroPendenteResponse>>> Pendentes(CancellationToken ct) =>
        Ok(await service.PendentesAsync(ct));

    [Authorize(Policy = Politicas.PodeVerCarteira)]
    [HttpGet("{codigo}")]
    public async Task<ActionResult<ParametroActuarialResponse>> Get(string codigo, CancellationToken ct) => Ok(await service.GetAsync(codigo, ct));

    /// <summary>Versões do parâmetro, da mais recente para a mais antiga.</summary>
    [Authorize(Policy = Politicas.PodeVerCarteira)]
    [HttpGet("{codigo}/versoes")]
    public async Task<ActionResult<IReadOnlyList<ParametroVersaoResponse>>> Versoes(string codigo, CancellationToken ct) =>
        Ok(await service.ListVersoesAsync(codigo, ct));

    /// <summary>
    /// Cria uma versão nova. Ex.: { "valor": 2.5, "estado": "Oficial", "referenciaDocumento": "Tabela NOSSA 2027", "motivo": "..." }.
    /// Oficial exige referenciaDocumento; Calibrado exige metodo, periodoInicio e periodoFim.
    /// </summary>
    [Authorize(Policy = Politicas.PodeConfigurar)]
    [HttpPut("{codigo}")]
    public async Task<ActionResult<ParametroActuarialResponse>> Alterar(string codigo, AlterarParametroRequest request, CancellationToken ct) =>
        Ok(await service.AlterarAsync(codigo, request, ct));

    /// <summary>
    /// Importa a tabela da NOSSA: CSV com codigo,valor,unidade,estado,origem,justificacao,referencia (multipart no campo
    /// "ficheiro", text/csv no corpo, ou JSON { "csv": "..." }). Por omissão só simula (mostra antes e depois);
    /// ?gravar=true grava se nenhuma linha tiver erros. Importar a mesma tabela duas vezes não cria versões novas.
    /// </summary>
    [Authorize(Policy = Politicas.PodeConfigurar)]
    [EnableRateLimiting(Politicas.LimiteUploads)]
    [HttpPost("importar")]
    [Consumes("multipart/form-data", "text/csv", "text/plain", "application/json")]
    [RequestSizeLimit(2 * 1024 * 1024)]
    public async Task<ActionResult<ImportacaoParametrosResponse>> Importar([FromQuery] bool gravar, CancellationToken ct)
    {
        var (_, conteudo) = await ObservacoesController.LerCorpoAsync(Request, ct);
        var texto = Encoding.UTF8.GetString(conteudo);
        if (Request.ContentType?.Contains("json", StringComparison.OrdinalIgnoreCase) == true)
        {
            try { texto = JsonDocument.Parse(texto).RootElement.GetProperty("csv").GetString() ?? ""; }
            catch (Exception e) when (e is JsonException or KeyNotFoundException or InvalidOperationException)
            { throw new DomainException("Envie { \"csv\": \"codigo,valor,unidade,estado,origem,justificacao,referencia\\n...\" } ou o CSV com Content-Type text/csv."); }
        }
        return Ok(await service.ImportarCsvAsync(texto, gravar, ct));
    }
}
