using CadeLabs.Domain.Catalogos;

namespace CadeLabs.Application.Configuracao;

/// <summary>
/// Códigos das fontes semeadas (do catálogo do domínio), para configuração e para a lista fixa de destinos do importador CHIRPS.
/// Regra 17: os services não os usam para decidir; decidem por tipo, papel e atribuição.
/// </summary>
public static class FontesConhecidas
{
    public const string Inamet = CatalogoFontes.Inamet;
    public const string Chirps = CatalogoFontes.Chirps;
    public const string ChirpsPentadas = CatalogoFontes.ChirpsPentadas;
    public const string Ggpen = CatalogoFontes.Ggpen;
    public const string Era5 = CatalogoFontes.Era5;
    public const string NasaPower = CatalogoFontes.NasaPower;
    public const string Simulada = CatalogoFontes.Simulada;
}
