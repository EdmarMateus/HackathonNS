using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Catalogos;

public record CulturaCatalogo(Cultura Cultura, bool Ativa);

/// <summary>
/// Catálogo das culturas do piloto. Só o Milho está activo (Anexo A.1: uma cultura); as outras ficam com Ativa = false.
/// Os restantes valores do enum <see cref="Cultura"/> mantêm-se apenas por compatibilidade histórica com a base de dados.
/// </summary>
public static class CatalogoCulturas
{
    public static readonly IReadOnlyList<CulturaCatalogo> Todas =
        Enum.GetValues<Cultura>().Select(c => new CulturaCatalogo(c, c == Cultura.Milho)).ToList();

    /// <summary>Culturas activas: as únicas aceites em parcelas, produtos e filtros.</summary>
    public static readonly IReadOnlyList<Cultura> Suportadas = Todas.Where(c => c.Ativa).Select(c => c.Cultura).ToList();

    public static bool Suportada(Cultura cultura) => Suportadas.Contains(cultura);
}
