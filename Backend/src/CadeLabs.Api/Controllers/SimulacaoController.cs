using System.Security.Claims;
using System.Text.Json;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Rules;
using CadeLabs.Infrastructure.Data;
using CadeLabs.Infrastructure.Integrations;
using CadeLabs.Api.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CadeLabs.Api.Controllers;

[ApiController, Authorize(Roles = "Cliente"), Route("api/v1/simulacoes")]
public sealed class SimulacaoController(AppDbContext db, NasaPowerClient nasa) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Criar(SimulacaoPedido pedido, CancellationToken ct)
    {
        if (pedido.CapitalAoa <= 0) return BadRequest(new { codigo = "VALIDACAO", mensagem = "O capital deve ser positivo." });
        var agricultorId = await AgricultorActual(ct);
        if (agricultorId is null) return Forbid();
        var campanha = await db.Set<Campanha>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == pedido.CampanhaId, ct);
        if (campanha is null || !await db.Set<Parcela>().AnyAsync(x => x.Id == campanha.ParcelaId && x.AgricultorId == agricultorId, ct)) return NotFound();
        var produto = await db.Set<Produto>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == campanha.ProdutoId && x.Estado == EstadoProdutoEnum.Aprovado, ct);
        if (produto is null) return Conflict(new { codigo = "PRODUTO_INDISPONIVEL" });
        if (pedido.CapitalAoa < produto.CapitalMinimoAoa || pedido.CapitalAoa > produto.CapitalMaximoAoa) return UnprocessableEntity(new { codigo = "REGRA_NEGOCIO", mensagem = "Capital fora dos limites do produto." });
        var parcela = await db.Set<Parcela>().AsNoTracking().SingleAsync(x => x.Id == campanha.ParcelaId, ct);
        var regras = JsonSerializer.Deserialize<RegrasCobertura>(produto.RegrasJson) ?? throw new InvalidDataException("Regras do produto inválidas.");
        var componentes = JsonSerializer.Deserialize<ComponentesPremio>(produto.ComponentesPremioJson) ?? new(0, 0, 0, 0, 0);

        try
        {
            var span = campanha.DataFim.DayNumber - campanha.DataInicio.DayNumber + 1;
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            var candidateWindows = new List<(DateOnly Start, DateOnly End)>();
            for (var year = campanha.DataInicio.Year - 1; year >= campanha.DataInicio.Year - 30; year--)
            {
                try
                {
                    var start = new DateOnly(year, campanha.DataInicio.Month, campanha.DataInicio.Day);
                    var end = start.AddDays(span - 1);
                    if (start >= new DateOnly(1981, 1, 1) && end <= today) candidateWindows.Add((start, end));
                }
                catch (ArgumentOutOfRangeException) { }
            }
            if (candidateWindows.Count == 0) return UnprocessableEntity(new { codigo = "HISTORICO_INDISPONIVEL", mensagem = "Não há janelas históricas dentro da cobertura temporal da fonte." });
            var allDays = await nasa.ObterPrecipitacaoDiaria(parcela.Latitude, parcela.Longitude,
                candidateWindows.Min(x => x.Start), candidateWindows.Max(x => x.End), ct);
            var byDate = allDays.ToDictionary(x => x.Data, x => x.ValorMm);
            var accumulated = new List<decimal>();
            foreach (var window in candidateWindows)
            {
                var rows = Enumerable.Range(0, window.End.DayNumber - window.Start.DayNumber + 1)
                    .Select(offset => new DiaObservado(window.Start.AddDays(offset), byDate.GetValueOrDefault(window.Start.AddDays(offset))));
                var result = CalculadoraAcumulado.Calcular(window.Start, window.End, rows);
                if (result.Valida) accumulated.Add(result.AcumuladoMm);
            }
            if (accumulated.Count == 0) return UnprocessableEntity(new { codigo = "HISTORICO_INSUFICIENTE", mensagem = "A fonte não devolveu janelas históricas diárias completas." });
            var premio = CalculadoraPremio.Calcular(regras, accumulated, pedido.CapitalAoa, componentes);
            var highest = regras.Niveis.Max(x => x.Fraccao);
            var severity = highest >= 1m ? NivelSeveridadeEnum.Cem : highest >= .5m ? NivelSeveridadeEnum.Cinquenta : highest >= .25m ? NivelSeveridadeEnum.VinteECinco : NivelSeveridadeEnum.SemActivacao;
            var detail = new
            {
                fonte = "NASA POWER Daily API",
                endpoint = "PRECTOTCORR",
                unidades = "mm/day",
                nota = "Efemérides históricas; não é previsão e não liquida sinistros.",
                janelaDias = span,
                janelasDisponiveis = candidateWindows.Count,
                campanhasHistoricas = accumulated.Count,
                campanhasExcluidasPorDadosIncompletos = candidateWindows.Count - accumulated.Count,
                componentes,
                regras,
                acumuladosHistoricosMm = accumulated,
                premioPuroAoa = premio.PremioPuro,
                frequenciaActivacao = premio.FrequenciaActivacao,
                perdaMaximaAoa = premio.PerdaMaximaAoa,
                niveis = regras.Niveis.Select(x => new { x.Nome, x.LimiteMm, sentido = regras.Sentido.ToString(), indemnizacaoAoa = Math.Round(pedido.CapitalAoa * x.Fraccao, 2) }),
                explicacao = new[] { $"O prémio usa {accumulated.Count} janelas históricas completas da mesma duração.",
                    "A precipitação é acumulada por janela; dias ausentes não são tratados como zero.",
                    "Estes dados históricos são uma estimativa de preço, não uma previsão da próxima campanha." }
            };
            var now = DateTimeOffset.UtcNow;
            var entity = Simulacao.Criar(Guid.NewGuid(), agricultorId.Value, parcela.Id, campanha.Id, produto.Id,
                pedido.CapitalAoa, premio.TaxaPura * 100m, premio.PremioComercial, severity,
                JsonSerializer.Serialize(detail), produto.VersaoRegras, now, now.AddMinutes(30));
            db.Add(entity); Auditar.Registar(db, User, HttpContext, "SimulacaoCriada", "Simulacao", entity.Id,
                new { produtoId = produto.Id, produto.VersaoRegras, campanhasHistoricas = accumulated.Count, dataFicticia = false });
            await db.SaveChangesAsync(ct);
            return CreatedAtAction(nameof(Obter), new { id = entity.Id }, new
            {
                simulacaoId = entity.Id,
                capitalAoa = entity.CapitalAoa,
                premioPuroAoa = premio.PremioPuro,
                premioAoa = entity.PremioAoa,
                expiraEm = entity.ExpiraEm,
                campanhasHistoricas = premio.CampanhasUtilizadas,
                frequenciaActivacao = premio.FrequenciaActivacao,
                perdaMaximaAoa = premio.PerdaMaximaAoa,
                versaoCondicoes = $"v{entity.VersaoRegras}",
                niveis = detail.niveis,
                explicacao = detail.explicacao
            });
        }
        catch (HttpRequestException)
        {
            return StatusCode(503, new { codigo = "FORNECEDOR_INDISPONIVEL", mensagem = "NASA POWER não respondeu; nenhuma simulação foi criada." });
        }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested)
        {
            return StatusCode(503, new { codigo = "FORNECEDOR_TIMEOUT", mensagem = "A consulta NASA POWER excedeu o tempo limite." });
        }
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Obter(Guid id, CancellationToken ct)
    {
        var owner = await AgricultorActual(ct);
        var item = await db.Set<Simulacao>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == id && x.AgricultorId == owner, ct);
        return item is null ? NotFound() : Ok(new
        {
            simulacaoId = item.Id,
            item.CapitalAoa,
            item.PremioAoa,
            item.ExpiraEm,
            detalhe = JsonDocument.Parse(item.DetalheJson).RootElement
        });
    }

    private async Task<Guid?> AgricultorActual(CancellationToken ct)
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(claim, out var id)
            ? await db.Set<Utilizador>().Where(x => x.Id == id && x.Activo).Select(x => x.AgricultorId).SingleOrDefaultAsync(ct)
            : null;
    }
}

public sealed record SimulacaoPedido(Guid CampanhaId, decimal CapitalAoa);
