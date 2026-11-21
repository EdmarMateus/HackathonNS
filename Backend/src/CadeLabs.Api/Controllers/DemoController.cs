using System.Security.Cryptography;
using System.Text;
using CadeLabs.Domain.Rules;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CadeLabs.Api.Controllers;

[ApiController, Authorize(Roles = "Gestor"), Route("api/v1/demo")]
public sealed class DemoController(IConfiguration config, IWebHostEnvironment environment) : ControllerBase
{
    private static readonly RegrasCobertura Drought = new(SentidoLimiar.AteLimite,
        [new("25%", 80, .25m), new("50%", 60, .50m), new("75%", 40, .75m), new("100%", 20, 1m)], "demo-v1");
    private static readonly RegrasCobertura Excess = new(SentidoLimiar.DesdeLimite,
        [new("25%", 180, .25m), new("50%", 220, .50m), new("75%", 260, .75m), new("100%", 300, 1m)], "demo-v1");

    [HttpPost("cenarios")]
    public IActionResult Cenario(DemoCenarioPedido pedido)
    {
        if (!Enabled()) return NotFound();
        var name = pedido.Cenario.Trim();
        var date = pedido.DataReferencia ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var start = date.AddDays(-29);
        var rules = name.Equals("Excesso", StringComparison.OrdinalIgnoreCase) ? Excess : Drought;
        if (name.Equals("EventoDuplicado", StringComparison.OrdinalIgnoreCase))
            return Conflict(new { codigo = "SINISTRO_DUPLICADO", cenario = name, dadosFicticios = true, mensagem = "A mesma chave da janela demonstrativa já foi aplicada; a segunda liquidação é impedida." });
        if (!new[] { "SemActivacao", "Seca", "Excesso", "DadosEmFalta", "FontesDivergentes" }.Contains(name, StringComparer.OrdinalIgnoreCase))
            return BadRequest(new { codigo = "CENARIO_INVALIDO", cenarios = new[] { "SemActivacao", "Seca", "Excesso", "DadosEmFalta", "FontesDivergentes", "EventoDuplicado" } });
        var mmPerDay = name.Equals("Seca", StringComparison.OrdinalIgnoreCase) ? 0.5m :
            name.Equals("Excesso", StringComparison.OrdinalIgnoreCase) ? 10m :
            name.Equals("SemActivacao", StringComparison.OrdinalIgnoreCase) ? 5m : 0m;
        var days = Enumerable.Range(0, 30).Where(i => !(name.Equals("DadosEmFalta", StringComparison.OrdinalIgnoreCase) && i == 10))
            .Select(i => new DiaObservado(start.AddDays(i), mmPerDay));
        var window = CalculadoraAcumulado.Calcular(start, date, days);
        decimal? confirmation = name.Equals("FontesDivergentes", StringComparison.OrdinalIgnoreCase) ? 150m : null;
        var result = MotorDeActivacao.Avaliar(rules, 100_000m, window, confirmation);
        var fixtureHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{name}|{date:yyyy-MM-dd}|{result.AcumuladoMm}"))).ToLowerInvariant();
        return Ok(new
        {
            cenario = name,
            dataReferencia = date,
            janela = new { inicio = start, fim = date },
            estado = result.Estado.ToString(),
            acumuladoMm = window.Valida ? result.AcumuladoMm : (decimal?)null,
            diasEsperados = window.DiasEsperados,
            diasValidos = window.DiasValidos,
            nivel = result.Nivel?.Nome,
            indemnizacaoAoa = result.Indemnizacao,
            motivo = result.Motivo,
            dadosFicticios = true,
            podeLiquidar = false,
            fonte = "FIXTURE-SINTETICO-DEMO",
            checksumDemonstrativo = fixtureHash,
            aviso = "Cenário sintético isolado; não cria apólice, sinistro ou pagamento e não representa observação real."
        });
    }

    [HttpPost("reiniciar")]
    public IActionResult Reiniciar()
    {
        if (!Enabled()) return NotFound();
        return Ok(new { estado = "limpo", dadosAlterados = false, mensagem = "Os cenários são fixtures sem estado persistido; não havia dados demonstrativos para apagar." });
    }

    private bool Enabled() => environment.IsDevelopment() || bool.TryParse(config["Demo:Enabled"], out var enabled) && enabled;
}

public sealed record DemoCenarioPedido(string Cenario, DateOnly? DataReferencia);
