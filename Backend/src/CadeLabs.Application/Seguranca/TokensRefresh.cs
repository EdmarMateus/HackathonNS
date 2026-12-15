using System.Security.Cryptography;
using System.Text;

namespace CadeLabs.Application.Seguranca;

/// <summary>Refresh tokens: 256 bits aleatórios em base64url; na BD só o SHA-256 em hexadecimal.</summary>
public static class TokensRefresh
{
    public const int Bytes = 32;

    public static string Gerar() =>
        Convert.ToBase64String(RandomNumberGenerator.GetBytes(Bytes)).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    public static string Hash(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token))).ToLowerInvariant();
}
