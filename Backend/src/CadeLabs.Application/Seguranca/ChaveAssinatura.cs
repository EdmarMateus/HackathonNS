using System.Security.Cryptography;
using System.Text;

namespace CadeLabs.Application.Seguranca;

public enum OrigemChaveAssinatura
{
    /// <summary>Autenticacao:ChaveAssinatura (variável de ambiente ou user-secrets).</summary>
    Configuracao = 1,
    /// <summary>Gerada ao arrancar e perdida ao reiniciar (só desenvolvimento e testes).</summary>
    Efemera = 2,
    /// <summary>Gerada no primeiro arranque e guardada na base de dados (produção sem configuração).</summary>
    BaseDados = 3
}

/// <summary>Regras puras da chave HMAC-SHA256 dos tokens: de onde vem, tamanho mínimo e geração.</summary>
public static class ChaveAssinatura
{
    /// <summary>HS256 exige pelo menos 256 bits.</summary>
    public const int BytesMinimos = 32;
    public const int BytesGerados = 64;
    public const string NomeSegredo = "jwt:chave-assinatura";

    public static OrigemChaveAssinatura Decidir(string? configurada, bool desenvolvimento) =>
        !string.IsNullOrWhiteSpace(configurada) ? OrigemChaveAssinatura.Configuracao
        : desenvolvimento ? OrigemChaveAssinatura.Efemera
        : OrigemChaveAssinatura.BaseDados;

    /// <summary>A chave configurada pode vir em base64 ("base64:...") ou como texto. Curta demais → erro (nunca se estende).</summary>
    public static byte[] Ler(string configurada)
    {
        var bytes = configurada.StartsWith("base64:", StringComparison.Ordinal)
            ? Convert.FromBase64String(configurada["base64:".Length..])
            : Encoding.UTF8.GetBytes(configurada);
        if (bytes.Length < BytesMinimos)
            throw new InvalidOperationException(
                $"Autenticacao:ChaveAssinatura tem {bytes.Length} bytes; são precisos pelo menos {BytesMinimos}.");
        return bytes;
    }

    public static byte[] Gerar() => RandomNumberGenerator.GetBytes(BytesGerados);
}
