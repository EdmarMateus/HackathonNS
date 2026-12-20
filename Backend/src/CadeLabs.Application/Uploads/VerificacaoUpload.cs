using System.Text;
using CadeLabs.Domain.Exceptions;

namespace CadeLabs.Application.Uploads;

/// <summary>O que o conteúdo é, pelos bytes (nunca pela extensão).</summary>
public enum TipoConteudo { Desconhecido = 0, Csv = 1, Zip = 2, GeoJson = 3, Json = 4, Xlsx = 5, Binario = 6 }

/// <summary>
/// Regras de segurança dos uploads (funções puras): tipo pelo conteúdo e nome saneado.
/// </summary>
public static class VerificacaoUpload
{
    private static readonly byte[] AssinaturaZip = [0x50, 0x4B, 0x03, 0x04];
    private static readonly byte[] AssinaturaZipVazio = [0x50, 0x4B, 0x05, 0x06];

    /// <summary>Tipo pelo início do conteúdo (até alguns KB). Xlsx é um zip com [Content_Types].xml e xl/.</summary>
    public static TipoConteudo Detectar(ReadOnlySpan<byte> inicio, Func<bool>? zipEXlsx = null)
    {
        if (inicio.StartsWith(AssinaturaZip) || inicio.StartsWith(AssinaturaZipVazio))
            return zipEXlsx?.Invoke() == true ? TipoConteudo.Xlsx : TipoConteudo.Zip;
        if (inicio.IndexOf((byte)0) >= 0) return TipoConteudo.Binario;
        var texto = inicio;
        if (texto.StartsWith((ReadOnlySpan<byte>)[0xEF, 0xBB, 0xBF])) texto = texto[3..];
        // Texto: tem de ser UTF-8 válido (ou só cortado no fim da amostra) ou Windows-1252 sem caracteres de controlo.
        var s = Encoding.UTF8.GetString(texto).TrimStart();
        if (s.Count(c => char.IsControl(c) && c is not ('\r' or '\n' or '\t')) > 0) return TipoConteudo.Binario;
        if (s.StartsWith('{') || s.StartsWith('['))
            return s.Contains("\"type\"", StringComparison.Ordinal) && (s.Contains("FeatureCollection") || s.Contains("\"Feature\"")
                   || s.Contains("Polygon") || s.Contains("\"coordinates\"")) ? TipoConteudo.GeoJson : TipoConteudo.Json;
        var primeira = s.Split('\n', 2)[0];
        return primeira.IndexOfAny([',', ';', '\t', '|']) >= 0 || s.Contains('\n') ? TipoConteudo.Csv : TipoConteudo.Desconhecido;
    }

    /// <summary>Exige um dos tipos aceites. Xlsx tem uma mensagem própria.</summary>
    public static void Exigir(TipoConteudo tipo, params TipoConteudo[] aceites)
    {
        if (aceites.Contains(tipo)) return;
        if (tipo == TipoConteudo.Xlsx)
            throw new ValidacaoException("XLSX_NAO_ACEITE", "ficheiro",
                "Ficheiros xlsx não entram directamente: guarde a folha em CSV e envie o CSV.");
        throw new ValidacaoException("TIPO_NAO_ACEITE", "ficheiro",
            $"O conteúdo parece {Nome(tipo)}; aceita-se {string.Join(", ", aceites.Select(Nome))}. A extensão do nome não conta.");
    }

    public static string Nome(TipoConteudo t) => t switch
    {
        TipoConteudo.Csv => "CSV", TipoConteudo.Zip => "zip", TipoConteudo.GeoJson => "GeoJSON", TipoConteudo.Json => "JSON",
        TipoConteudo.Xlsx => "xlsx", TipoConteudo.Binario => "binário", _ => "desconhecido"
    };

    /// <summary>
    /// Nome para mostrar e auditar: só o último segmento, sem caracteres de controlo nem separadores, com tamanho limitado.
    /// Nunca se usa como caminho (os ficheiros guardam-se pelo hash).
    /// </summary>
    public static string NomeSeguro(string? nome, int maximo = 120)
    {
        var n = (nome ?? "").Replace('\\', '/');
        n = n[(n.LastIndexOf('/') + 1)..];
        var limpo = new StringBuilder();
        foreach (var c in n.Normalize(NormalizationForm.FormC))
            limpo.Append(char.IsLetterOrDigit(c) || c is '.' or '-' or '_' or ' ' or '(' or ')' ? c : '_');
        var r = limpo.ToString().Trim().TrimStart('.');
        if (r.Length == 0) r = "ficheiro";
        return r.Length > maximo ? r[..maximo] : r;
    }

}
