using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Catalogos;

/// <summary>
/// Catálogo das culturas suportadas no MVP.
/// Os restantes valores do enum <see cref="Cultura"/> mantêm-se apenas por compatibilidade histórica com a base de dados.
/// </summary>
public static class CatalogoCulturas
{
    public static readonly IReadOnlyList<Cultura> Suportadas =
        [Cultura.Mandioca, Cultura.Milho, Cultura.BatataDoce, Cultura.Amendoim];

    public static bool Suportada(Cultura cultura) => Suportadas.Contains(cultura);
}
