using System.Text.Json;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Rules;
using CadeLabs.Api.Infrastructure;
using CadeLabs.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CadeLabs.Api.Controllers;

[ApiController, Route("api/v1/produtos")]
public sealed class ProdutoController(AppDbContext db) : ControllerBase
{
    [Authorize, HttpGet]
    public async Task<IActionResult> Listar(CancellationToken ct) => Ok(await db.Set<Produto>().AsNoTracking()
        .Where(x => x.Estado == EstadoProdutoEnum.Aprovado).OrderBy(x => x.Nome).ToListAsync(ct));

    [Authorize, HttpGet("{id:guid}")]
    public async Task<IActionResult> Obter(Guid id, CancellationToken ct)
    {
        var item = await db.Set<Produto>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == id && x.Estado == EstadoProdutoEnum.Aprovado, ct);
        return item is null ? NotFound() : Ok(item);
    }

    [Authorize(Roles = "Gestor"), HttpPost]
    public async Task<IActionResult> Criar(ProdutoPedido p, CancellationToken ct)
    {
        if (!Enum.TryParse<TipoRiscoEnum>(p.TipoRisco, true, out var risco) || !Enum.TryParse<SentidoLimiar>(p.Regras.Sentido, true, out var sentido)) return BadRequest();
        if ((risco == TipoRiscoEnum.Seca) != (sentido == SentidoLimiar.AteLimite))
            return UnprocessableEntity(new { codigo = "REGRA_NEGOCIO", mensagem = "Seca usa limiar inclusivo até ao limite; excesso de chuva usa limiar desde o limite." });
        var validacao = ValidarRegras(sentido, p.Regras.Niveis);
        if (validacao is not null) return UnprocessableEntity(new { codigo = "REGRA_NEGOCIO", mensagem = validacao });
        if (p.CapitalMinimoAoa < 0 || p.CapitalMaximoAoa < p.CapitalMinimoAoa ||
            new[] { p.ComponentesPremio.MargemRisco, p.ComponentesPremio.Despesas, p.ComponentesPremio.Resseguro, p.ComponentesPremio.MargemComercial, p.ComponentesPremio.Impostos }.Any(x => x is < 0 or > 1)) return BadRequest();
        var regionJson = JsonSerializer.Serialize(p.Regiao);
        if (!RegiaoProduto.TryBounds(regionJson, out _, out _, out _, out _))
            return UnprocessableEntity(new { codigo = "REGIAO_INVALIDA", mensagem = "Regiao deve declarar latitudeMin, latitudeMax, longitudeMin e longitudeMax em graus decimais." });
        var regras = JsonSerializer.Serialize(new RegrasCobertura(sentido,
            p.Regras.Niveis.Select(x => new NivelPagamento(x.Nome, x.LimiteMm, x.Fraccao)).ToList(), "v1"));
        var item = Produto.Criar(Guid.NewGuid(), p.Codigo.Trim(), p.Nome.Trim(), p.Descricao.Trim(), risco, regras,
            JsonSerializer.Serialize(p.ComponentesPremio), p.FornecedorPrincipal.Trim(), p.FornecedorConfirmacao.Trim(),
            regionJson, p.CapitalMinimoAoa, p.CapitalMaximoAoa, p.TextoCondicoes.Trim(), DateTimeOffset.UtcNow);
        db.Add(item); Auditar.Registar(db, User, HttpContext, "ProdutoCriado", "Produto", item.Id);
        await db.SaveChangesAsync(ct); return CreatedAtAction(nameof(Obter), new { id = item.Id }, item);
    }

    [Authorize(Roles = "Gestor"), HttpPut("{id:guid}/regras")]
    public async Task<IActionResult> Regras(Guid id, RegrasPedido p, CancellationToken ct)
    {
        var item = await db.Set<Produto>().SingleOrDefaultAsync(x => x.Id == id, ct);
        if (item is null) return NotFound();
        if (item.Estado != EstadoProdutoEnum.Rascunho) return Conflict(new { codigo = "CONFLITO", mensagem = "Só um produto em rascunho pode alterar regras." });
        if (!Enum.TryParse<SentidoLimiar>(p.Sentido, true, out var sentido)) return BadRequest();
        if ((item.TipoRisco == TipoRiscoEnum.Seca) != (sentido == SentidoLimiar.AteLimite)) return UnprocessableEntity(new { codigo = "REGRA_NEGOCIO", mensagem = "O sentido do limiar deve corresponder ao tipo de risco." });
        var error = ValidarRegras(sentido, p.Niveis);
        if (error is not null) return UnprocessableEntity(new { codigo = "REGRA_NEGOCIO", mensagem = error });
        item.ActualizarRegras(JsonSerializer.Serialize(new RegrasCobertura(sentido,
            p.Niveis.Select(x => new NivelPagamento(x.Nome, x.LimiteMm, x.Fraccao)).ToList(), $"v{item.VersaoRegras + 1}")));
        Auditar.Registar(db, User, HttpContext, "RegrasProdutoActualizadas", "Produto", item.Id, new { item.VersaoRegras });
        await db.SaveChangesAsync(ct); return Ok(new { item.Id, item.VersaoRegras, regras = item.RegrasJson });
    }

    [Authorize(Roles = "Gestor"), HttpPost("{id:guid}/aprovar")]
    public async Task<IActionResult> Aprovar(Guid id, CancellationToken ct)
    {
        var item = await db.Set<Produto>().SingleOrDefaultAsync(x => x.Id == id, ct);
        if (item is null) return NotFound();
        if (item.Estado != EstadoProdutoEnum.Rascunho) return Conflict();
        item.Aprovar(); Auditar.Registar(db, User, HttpContext, "ProdutoAprovado", "Produto", item.Id, new { item.VersaoRegras });
        await db.SaveChangesAsync(ct); return Ok(new { item.Id, estado = item.Estado.ToString() });
    }

    [Authorize(Roles = "Gestor"), HttpPost("{id:guid}/retirar")]
    public async Task<IActionResult> Retirar(Guid id, CancellationToken ct)
    {
        var item = await db.Set<Produto>().SingleOrDefaultAsync(x => x.Id == id, ct);
        if (item is null) return NotFound();
        if (item.Estado != EstadoProdutoEnum.Aprovado) return Conflict(new { codigo = "CONFLITO", mensagem = "Só um produto aprovado pode ser retirado." });
        item.Retirar(); Auditar.Registar(db, User, HttpContext, "ProdutoRetirado", "Produto", item.Id);
        await db.SaveChangesAsync(ct); return Ok(new { item.Id, estado = item.Estado.ToString() });
    }

    private static string? ValidarRegras(SentidoLimiar sentido, IReadOnlyList<NivelPedido> niveis)
    {
        if (niveis.Count == 0) return "É necessário declarar pelo menos um nível.";
        if (niveis.Any(x => string.IsNullOrWhiteSpace(x.Nome)) || niveis.Select(x => x.Nome).Distinct(StringComparer.OrdinalIgnoreCase).Count() != niveis.Count) return "Cada nível deve ter um nome único.";
        if (niveis.Any(x => x.LimiteMm < 0 || x.Fraccao is <= 0 or > 1)) return "Limites devem ser não negativos e indemnizações entre 0 e 1.";
        if (niveis.Select(x => x.Fraccao).Distinct().Count() != niveis.Count) return "Cada nível deve ter uma indemnização distinta.";
        var ordered = niveis.OrderBy(x => x.Fraccao).ToArray();
        for (var i = 1; i < ordered.Length; i++)
        {
            var valid = sentido == SentidoLimiar.AteLimite
                ? ordered[i].LimiteMm < ordered[i - 1].LimiteMm
                : ordered[i].LimiteMm > ordered[i - 1].LimiteMm;
            if (!valid) return "Os limiares devem avançar de forma consistente com os níveis de indemnização.";
        }
        return null;
    }
}

public sealed record NivelPedido(string Nome, decimal LimiteMm, decimal Fraccao);
public sealed record RegrasPedido(string Sentido, IReadOnlyList<NivelPedido> Niveis);
public sealed record ProdutoPedido(string Codigo, string Nome, string Descricao, string TipoRisco,
    RegrasPedido Regras, ComponentesPremio ComponentesPremio, string FornecedorPrincipal, string FornecedorConfirmacao,
    RegiaoProdutoPedido Regiao, decimal CapitalMinimoAoa, decimal CapitalMaximoAoa, string TextoCondicoes);
public sealed record RegiaoProdutoPedido(decimal LatitudeMin, decimal LatitudeMax, decimal LongitudeMin, decimal LongitudeMax);
