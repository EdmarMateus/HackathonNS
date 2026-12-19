using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Catalogos;

public record CulturaCatalogo(Cultura Cultura, bool Ativa);

/// <summary>
/// Catálogo das culturas do piloto: Milho, Feijão e Batata-doce, as que têm camada de aptidão do solo do GGPN (docs/DADOS_GGPN.md).
/// Os restantes valores do enum <see cref="Cultura"/> mantêm-se apenas por compatibilidade histórica com a base de dados.
/// </summary>
public static class CatalogoCulturas
{
    /// <summary>Culturas activas: as únicas aceites em parcelas, produtos e filtros.</summary>
    public static readonly IReadOnlyList<Cultura> Suportadas = [Cultura.Milho, Cultura.Feijao, Cultura.BatataDoce];

    public static readonly IReadOnlyList<CulturaCatalogo> Todas =
        Enum.GetValues<Cultura>().Select(c => new CulturaCatalogo(c, Suportadas.Contains(c))).ToList();

    public static bool Suportada(Cultura cultura) => Suportadas.Contains(cultura);
}
