namespace CadeLabs.Domain.Regras;

/// <summary>
/// Campanha agrícola de 1 de Agosto a 31 de Julho: cobre as sete épocas chuvosas do INAMET
/// (a mais cedo começa a 1/Ago, a mais tarde acaba a 3/Jun). Ex.: 20/11/2026 → "2026/2027"; 15/03/2027 → "2026/2027".
/// </summary>
public static class Campanha
{
    public const int MesInicio = 8;

    public static string De(DateOnly data)
    {
        var ano = data.Month >= MesInicio ? data.Year : data.Year - 1;
        return $"{ano}/{ano + 1}";
    }

    public static bool Valida(string? campanha)
    {
        if (campanha is not { Length: 9 } || campanha[4] != '/')
            return false;
        return int.TryParse(campanha[..4], out var a) && int.TryParse(campanha[5..], out var b) && b == a + 1 && a is > 2000 and < 2100;
    }
}
