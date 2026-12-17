namespace CadeLabs.Application.Configuracao;

/// <summary>
/// Códigos das fontes semeadas, para configuração e para a lista fixa de destinos do importador CHIRPS (controller).
/// Regra 17: os services não os usam para decidir; decidem por tipo, papel e atribuição.
/// </summary>
public static class FontesConhecidas
{
    public const string Inamet = "INAMET";
    public const string Chirps = "CHIRPS";
    public const string ChirpsPentadas = "CHIRPS_PENTADAS";
    public const string Ggpen = "GGPEN";
    public const string Era5 = "ERA5";
    public const string NasaPower = "NASA_POWER";
    public const string Simulada = "SIMULADA";
}
