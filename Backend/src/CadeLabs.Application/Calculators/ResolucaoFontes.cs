using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.Calculators;

/// <summary>
/// Que fonte serve cada papel em cada província. Função pura: a primeira atribuição (por prioridade) cuja fonte é elegível.
/// Principal e Contingência (que substitui a principal) exigem fonte activa e Provisória ou Homologada
/// (dados em quarentena ou sombra nunca decidem, regra 19). Confirmação exige fonte activa e fora de quarentena.
/// Papel Sombra e Desactivada nunca servem: a Sombra é ingerida e comparada, mas fica fora das decisões.
/// </summary>
public static class ResolucaoFontes
{
    /// <summary>Papéis que podem dar o valor usado nas decisões, por ordem.</summary>
    public static readonly PapelFonte[] PapeisDeDecisao = [PapelFonte.Principal, PapelFonte.Contingencia];

    public static bool Elegivel(FonteDados fonte, PapelFonte papel) =>
        fonte.Activa && papel switch
        {
            PapelFonte.Principal or PapelFonte.Contingencia => fonte.Estado is EstadoFonte.Provisoria or EstadoFonte.Homologada,
            PapelFonte.Confirmacao => fonte.Estado != EstadoFonte.Quarentena,
            _ => false
        };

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
