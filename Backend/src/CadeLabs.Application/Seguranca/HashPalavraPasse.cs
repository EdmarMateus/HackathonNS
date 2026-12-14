using System.Security.Cryptography;
using System.Text;

namespace CadeLabs.Application.Seguranca;

/// <summary>
/// PBKDF2-HMAC-SHA256 sem pacotes: sal aleatório de 16 bytes por utilizador, hash de 32 bytes, guardado como
/// "pbkdf2$iterações$sal$hash" (base64), para poder subir as iterações depois. Comparação em tempo constante.
/// </summary>
public static class HashPalavraPasse
{
    public const string Prefixo = "pbkdf2";
    public const int BytesSal = 16;
    public const int BytesHash = 32;

    public static string Gerar(string palavraPasse, int iteracoes)
    {
        var sal = RandomNumberGenerator.GetBytes(BytesSal);
        var hash = Derivar(palavraPasse, sal, iteracoes);
        return $"{Prefixo}${iteracoes}${Convert.ToBase64String(sal)}${Convert.ToBase64String(hash)}";
    }

    /// <summary>false também para um formato inválido (nunca lança).</summary>
    public static bool Verificar(string palavraPasse, string guardado)
    {
        if (!Ler(guardado, out var iteracoes, out var sal, out var esperado))
            return false;
        return CryptographicOperations.FixedTimeEquals(Derivar(palavraPasse, sal, iteracoes), esperado);
    }

    public static bool PrecisaActualizar(string guardado, int iteracoesActuais) =>
        !Ler(guardado, out var iteracoes, out _, out _) || iteracoes < iteracoesActuais;

    /// <summary>Gasta o mesmo tempo que uma verificação real quando a conta não existe (o tempo não revela contas).</summary>
    public static void VerificarFalso(string palavraPasse, int iteracoes) =>
        _ = Derivar(palavraPasse, SalFalso, iteracoes);

    private static readonly byte[] SalFalso = RandomNumberGenerator.GetBytes(BytesSal);

    private static byte[] Derivar(string palavraPasse, byte[] sal, int iteracoes) =>
        Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(palavraPasse), sal, iteracoes, HashAlgorithmName.SHA256, BytesHash);

    private static bool Ler(string guardado, out int iteracoes, out byte[] sal, out byte[] hash)
    {
        iteracoes = 0; sal = []; hash = [];
        var partes = guardado.Split('$');
        if (partes.Length != 4 || partes[0] != Prefixo || !int.TryParse(partes[1], out iteracoes) || iteracoes < 1)
            return false;
        try
        {
            sal = Convert.FromBase64String(partes[2]);
            hash = Convert.FromBase64String(partes[3]);
        }
        catch (FormatException) { return false; }
        return sal.Length == BytesSal && hash.Length == BytesHash;
    }
}
