using CadeLabs.Application.Configuracao;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Models;
using CadeLabs.Domain.Entities;

namespace CadeLabs.Application.Adapters;

/// <summary>Fonte simulada: devolve os cenários configurados (dados de demonstração, nunca reais).</summary>
public class FonteSimuladaAdapter(OpcoesFonteSimulada opcoes) : IFonteClimaticaAdapter
{
    public Task<IReadOnlyList<ObservacaoV1>> ObterObservacoesAsync(LocalObservacao local, DateOnly inicio, DateOnly fim, CancellationToken ct)
    {
        var resultado = opcoes.Cenarios
            .Where(c => string.Equals(c.Local, local.Codigo, StringComparison.OrdinalIgnoreCase))
            .SelectMany(c => c.Milimetros.Select((mm, i) => (Dia: c.Inicio.AddDays(i), Mm: mm)))
            .Where(x => x.Dia >= inicio && x.Dia <= fim)
            .Select(x => new ObservacaoV1(opcoes.Fonte, opcoes.Versao, local.Codigo, x.Dia, x.Dia, x.Mm))
            .ToList();
        return Task.FromResult<IReadOnlyList<ObservacaoV1>>(resultado);
    }
}
