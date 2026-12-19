namespace CadeLabs.Domain.Catalogos;

/// <summary>
/// Catálogo dos códigos das fontes semeadas (dados de referência, não regras). Regra 17: nenhum service decide pelo código de
/// uma fonte; decide por tipo, papel e atribuição. Estes códigos servem a seed, a configuração e as listas fixas de destinos.
/// </summary>
public static class CatalogoFontes
{
    public const string Inamet = "INAMET";
    public const string Chirps = "CHIRPS";
    public const string ChirpsPentadas = "CHIRPS_PENTADAS";
    public const string Ggpen = "GGPEN";
    public const string Era5 = "ERA5";
    public const string Copernicus = "COPERNICUS";
    public const string Ecmwf = "ECMWF";
    public const string NasaPower = "NASA_POWER";
    public const string Simulada = "SIMULADA";
    public const string NossaEstacoes = "NOSSA_ESTACOES";
}
