using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Infrastructure.Data;
using CadeLabs.Infrastructure.Integrations;
using CadeLabs.Api.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CadeLabs.Api.Controllers;

[ApiController, Authorize(Roles = "Gestor"), Route("api/v1")]
public sealed class ObservacaoController(AppDbContext db, NasaPowerClient nasa) : ControllerBase
{
    [HttpGet("fornecedores")]
    public IActionResult Fornecedores() => Ok(new[]
    {
        new { id = "NASA-POWER", nome = "NASA POWER Daily API", indicador = "PRECTOTCORR", unidade = "mm/day", custo = "sem custo de acesso", estado = "disponível", licenca = "NASA POWER data; confirmar atribuição do produto usado" },
        new { id = "CSV-DEMONSTRACAO", nome = "Importação CSV de demonstração", indicador = "PRECTOTCORR", unidade = "mm/day", custo = "n/a", estado = "sob carregamento explícito", licenca = "dados fornecidos pelo operador; origem identificada por linha" }
    });

    [HttpPost("observacoes/sincronizar")]
    public async Task<IActionResult> Sincronizar(SincronizarObservacaoPedido p, CancellationToken ct)
    {
        if (p.Fim < p.Inicio || p.Fim.DayNumber - p.Inicio.DayNumber > 366) return BadRequest(new { codigo = "VALIDACAO", mensagem = "Intervalo inválido ou superior a 367 dias." });
        var parcela = await db.Set<Parcela>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == p.ParcelaId, ct);
        if (parcela is null) return NotFound();
        if (!string.Equals(p.Fornecedor, "NASA-POWER", StringComparison.OrdinalIgnoreCase)) return UnprocessableEntity(new { codigo = "FORNECEDOR_NAO_SUPORTADO" });
        IReadOnlyList<CadeLabs.Domain.Rules.DiaObservado> values;
        try { values = await nasa.ObterPrecipitacaoDiaria(parcela.Latitude, parcela.Longitude, p.Inicio, p.Fim, ct); }
        catch (HttpRequestException) { return StatusCode(503, new { codigo = "FORNECEDOR_INDISPONIVEL" }); }
        catch (InvalidOperationException ex) { return UnprocessableEntity(new { codigo = "INTERVALO_FORA_DA_COBERTURA", mensagem = ex.Message }); }
        var existing = await db.Set<ObservacaoClimatica>().Where(x => x.Fonte == "NASA-POWER" && x.ParcelaId == parcela.Id && x.InicioPeriodo >= p.Inicio.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc) && x.InicioPeriodo < p.Fim.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc)).Select(x => x.InicioPeriodo).ToListAsync(ct);
        var set = existing.Select(x => DateOnly.FromDateTime(x.UtcDateTime)).ToHashSet();
        var now = DateTimeOffset.UtcNow;
        var inserted = 0;
        foreach (var row in values.Where(x => !set.Contains(x.Data)))
        {
            var start = new DateTimeOffset(row.Data.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc));
            var finalized = row.Data < DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-5));
            var raw = row.ValorMm;
            var checksum = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"NASA-POWER|PRECTOTCORR|{row.Data:yyyyMMdd}|{raw?.ToString(CultureInfo.InvariantCulture) ?? "MISSING"}"))).ToLowerInvariant();
            db.Add(ObservacaoClimatica.Criar(Guid.NewGuid(), parcela.Id, "NASA-POWER", "daily-UTC", "PRECTOTCORR",
                parcela.Latitude, parcela.Longitude, start, start.AddDays(1), raw, "mm/day",
                finalized ? EstadoFinalizacaoEnum.Final : EstadoFinalizacaoEnum.Preliminar, raw, "mm/day", checksum,
                raw is null ? "Ausente" : finalized ? "Final" : "Preliminar", "https://power.larc.nasa.gov/api/temporal/daily/point", now));
            inserted++;
        }
        var syncId = Guid.NewGuid();
        Auditar.Registar(db, User, HttpContext, "ObservacoesSincronizadas", "Sincronizacao", syncId,
            new { parcelaId = parcela.Id, fornecedor = "NASA-POWER", recebidos = values.Count, inseridos = inserted });
        await db.SaveChangesAsync(ct);
        return Ok(new { sincronizacaoId = syncId, fornecedor = "NASA-POWER", ficticio = false, recebidos = values.Count, inseridos = inserted, duplicadosIgnorados = values.Count - inserted, unidade = "mm/day", marcadorAusente = -999 });
    }

    [HttpPost("observacoes/importar"), RequestSizeLimit(5_000_000)]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> Importar([FromForm] ImportacaoCsvPedido pedido, CancellationToken ct)
    {
        var ficheiro = pedido.Ficheiro;
        if (ficheiro.Length == 0 || ficheiro.Length > 5_000_000) return BadRequest(new { codigo = "VALIDACAO", mensagem = "CSV vazio ou maior que 5 MB." });
        using var reader = new StreamReader(ficheiro.OpenReadStream());
        var first = await reader.ReadLineAsync(ct);
        if (first is null || !first.Trim().Equals("data,estacao,latitude,longitude,mm", StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { codigo = "CSV_INVALIDO", mensagem = "Cabeçalho esperado: data,estacao,latitude,longitude,mm" });
        var now = DateTimeOffset.UtcNow; var added = 0; var lineNo = 1;
        while (await reader.ReadLineAsync(ct) is { } line)
        {
            lineNo++; if (string.IsNullOrWhiteSpace(line)) continue;
            var parts = line.Split(',');
            if (parts.Length != 5 || !DateOnly.TryParse(parts[0], CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ||
                !decimal.TryParse(parts[2], CultureInfo.InvariantCulture, out var lat) || !decimal.TryParse(parts[3], CultureInfo.InvariantCulture, out var lon) ||
                !decimal.TryParse(parts[4], CultureInfo.InvariantCulture, out var mm) || mm < 0 || lat is < -90 or > 90 || lon is < -180 or >= 180)
                return BadRequest(new { codigo = "CSV_INVALIDO", linha = lineNo });
            var station = parts[1].Trim(); if (station.Length is < 1 or > 80) return BadRequest(new { codigo = "CSV_INVALIDO", linha = lineNo });
            var fonte = "CSV-DEMO:" + station;
            var start = new DateTimeOffset(date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc));
            if (await db.Set<ObservacaoClimatica>().AnyAsync(x => x.Fonte == fonte && x.ParcelaId == null && x.InicioPeriodo == start, ct)) continue;
            var checksum = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(line))).ToLowerInvariant();
            db.Add(ObservacaoClimatica.Criar(Guid.NewGuid(), null, fonte, "csv-demo-v1", "PRECTOTCORR", lat, lon,
                start, start.AddDays(1), mm, "mm/day", EstadoFinalizacaoEnum.Final, mm, "mm/day", checksum,
                "Fictício/demonstração — não usar em decisão real", null, now));
            added++;
        }
        var importId = Guid.NewGuid();
        Auditar.Registar(db, User, HttpContext, "CSVDemonstracaoImportado", "Importacao", importId, new { inseridos = added, dadosFicticios = true });
        await db.SaveChangesAsync(ct);
        return Ok(new { inseridos = added, dadosFicticios = true, aviso = "CSV importado está marcado como demonstração e não deve liquidar sinistros." });
    }

    [HttpGet("observacoes")]
    public async Task<IActionResult> Listar([FromQuery] Guid? parcelaId, [FromQuery] DateOnly? inicio, [FromQuery] DateOnly? fim, CancellationToken ct)
    {
        var q = db.Set<ObservacaoClimatica>().AsNoTracking().AsQueryable();
        if (parcelaId is not null) q = q.Where(x => x.ParcelaId == parcelaId);
        if (inicio is not null) q = q.Where(x => x.InicioPeriodo >= inicio.Value.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc));
        if (fim is not null) q = q.Where(x => x.InicioPeriodo < fim.Value.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc));
        return Ok(await q.OrderBy(x => x.InicioPeriodo).Take(5000).ToListAsync(ct));
    }

    [HttpGet("observacoes/qualidade")]
    public async Task<IActionResult> Qualidade([FromQuery] Guid? parcelaId, CancellationToken ct)
    {
        var q = db.Set<ObservacaoClimatica>().AsNoTracking().AsQueryable(); if (parcelaId is not null) q = q.Where(x => x.ParcelaId == parcelaId);
        var rows = await q.ToListAsync(ct);
        return Ok(new { total = rows.Count, finais = rows.Count(x => x.EstadoFinalizacao == EstadoFinalizacaoEnum.Final), preliminares = rows.Count(x => x.EstadoFinalizacao == EstadoFinalizacaoEnum.Preliminar), ausentes = rows.Count(x => x.Valor is null), ficticias = rows.Count(x => x.Fonte.StartsWith("CSV-DEMO:")), cobertura = rows.Count == 0 ? 0 : (decimal)rows.Count(x => x.Valor is not null) / rows.Count });
    }

    [HttpGet("observacoes/comparacao")]
    public async Task<IActionResult> Comparacao([FromQuery] Guid parcelaId, [FromQuery] DateOnly inicio, [FromQuery] DateOnly fim, CancellationToken ct)
    {
        var rows = await db.Set<ObservacaoClimatica>().AsNoTracking().Where(x => x.ParcelaId == parcelaId && x.Indicador == "PRECTOTCORR" && x.InicioPeriodo >= inicio.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc) && x.InicioPeriodo < fim.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc)).ToListAsync(ct);
        var sources = rows.GroupBy(x => x.Fonte).Select(g => new { fonte = g.Key, observacoes = g.Count(), completas = g.Count(x => x.Valor is not null), acumuladoMm = g.All(x => x.Valor is not null) ? g.Sum(x => x.Valor!.Value) : (decimal?)null, dadosFicticios = g.Key.StartsWith("CSV-DEMO:") }).ToList();
        return Ok(new { parcelaId, inicio, fim, fontes = sources, comparacaoPossivel = sources.Count > 1, aviso = "Fontes com coordenadas/produtos diferentes não são diretamente equivalentes." });
    }
}

public sealed record SincronizarObservacaoPedido(string Fornecedor, Guid ParcelaId, DateOnly Inicio, DateOnly Fim);
public sealed class ImportacaoCsvPedido { public IFormFile Ficheiro { get; set; } = null!; }
