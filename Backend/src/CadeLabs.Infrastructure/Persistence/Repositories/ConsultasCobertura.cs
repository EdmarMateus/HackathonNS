using CadeLabs.Application.Interfaces;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace CadeLabs.Infrastructure.Persistence.Repositories;

/// <summary>Leituras agregadas da cobertura: uma consulta agrupada por estação, nunca observação a observação.</summary>
public class ConsultasCobertura(AppDbContext context) : IConsultasCobertura
{
    public async Task<IReadOnlyList<ZonaGeografica>> ZonasAsync(CancellationToken ct) =>
        await context.ZonasGeograficas.AsNoTracking().ToListAsync(ct);

    /// <summary>Só a granularidade diária (as séries das estações). Dias com valor: dias distintos, sem Suspeito nem EmFalta.</summary>
    public async Task<IReadOnlyList<SerieEstacao>> SeriesEstacoesAsync(CancellationToken ct)
    {
        var estacoes = context.LocaisObservacao.Where(l => l.Tipo == TipoLocalObservacao.Estacao).Select(l => l.Id);
        var linhas = await context.ObservacoesPrecipitacao.AsNoTracking()
            .Where(o => o.Granularidade == Granularidade.Diaria && estacoes.Contains(o.LocalObservacaoId))
            .GroupBy(o => o.LocalObservacaoId)
            .Select(g => new
            {
                LocalId = g.Key,
                Primeira = g.Min(o => o.Inicio),
                Ultima = g.Max(o => o.Fim),
                Observacoes = g.Count(),
                Suspeitos = g.Count(o => o.Qualidade == QualidadeObservacao.Suspeito),
                DiasComValor = g.Where(o => o.Milimetros != null && o.Qualidade != QualidadeObservacao.Suspeito && o.Qualidade != QualidadeObservacao.EmFalta)
                    .Select(o => o.Inicio).Distinct().Count()
            })
            .ToListAsync(ct);
        return linhas.Select(l => new SerieEstacao(l.LocalId, l.Primeira, l.Ultima, l.DiasComValor, l.Observacoes, l.Suspeitos)).ToList();
    }

    public async Task<IReadOnlySet<RegiaoClimatica>> RegioesCalibradasAsync(CancellationToken ct)
    {
        var calibradas = await context.CalibracoesFonte.AsNoTracking().Where(c => c.Estado == EstadoCalibracao.Homologada)
            .Select(c => new { c.FonteDadosId, c.Regiao }).ToListAsync(ct);
        var margens = await context.MargensErroFonte.AsNoTracking().Where(m => m.Estado == EstadoMargem.Homologada)
            .Select(m => new { m.FonteDadosId, m.Regiao }).ToListAsync(ct);
        // Fecho dos dados (D9): Calibrada só com os parâmetros do produto (níveis e carregamento) em Calibrado ou Oficial.
        var codigos = CadeLabs.Application.Calculators.PremioNiveisCalculator.CodigosNecessarios;
        var confirmados = await context.ParametrosActuariais.AsNoTracking()
            .CountAsync(p => codigos.Contains(p.Codigo) && (p.Estado == EstadoParametro.Calibrado || p.Estado == EstadoParametro.Oficial), ct);
        if (confirmados < codigos.Count) return new HashSet<RegiaoClimatica>();
        return calibradas.Intersect(margens).Select(x => x.Regiao).ToHashSet();
    }
}
