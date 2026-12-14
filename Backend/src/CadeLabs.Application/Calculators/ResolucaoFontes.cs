using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.Calculators;

/// <summary>
/// Que fonte serve cada papel em cada província. Função pura: a primeira atribuição (por prioridade) cuja fonte é elegível.
/// Principal exige fonte activa e Provisória ou Homologada (dados em quarentena ou sombra nunca decidem, regra 19).
/// Confirmação e Contingência exigem fonte activa e fora de quarentena.
/// </summary>
public static class ResolucaoFontes
{
    public static bool Elegivel(FonteDados fonte, PapelFonte papel) =>
        fonte.Activa && (papel == PapelFonte.Principal
            ? fonte.Estado is EstadoFonte.Provisoria or EstadoFonte.Homologada
            : fonte.Estado != EstadoFonte.Quarentena);

    /// <summary>Ids das atribuições efectivas (uma, no máximo, por província e papel).</summary>
    public static IReadOnlySet<Guid> Efectivas(IEnumerable<AtribuicaoFonte> atribuicoes, IReadOnlyDictionary<Guid, FonteDados> fontes) =>
        atribuicoes
            .GroupBy(a => (a.Provincia, a.Papel))
            .Select(g => g.OrderBy(a => a.Prioridade)
                .FirstOrDefault(a => fontes.TryGetValue(a.FonteDadosId, out var f) && Elegivel(f, a.Papel)))
            .Where(a => a is not null)
            .Select(a => a!.Id)
            .ToHashSet();
}
