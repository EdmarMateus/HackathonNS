using System.IO.Compression;
using System.Text;
using CadeLabs.Application.Configuracao;
using CadeLabs.Domain.Exceptions;

namespace CadeLabs.Application.Uploads;

/// <summary>O que o conteúdo é, pelos bytes (nunca pela extensão).</summary>
public enum TipoConteudo { Desconhecido = 0, Csv = 1, Zip = 2, GeoJson = 3, Json = 4, Xlsx = 5, Binario = 6 }

/// <summary>Entrada de um zip já verificada. O nome é só informativo: nunca se usa como caminho.</summary>
public record EntradaZip(string Nome, string Pasta, long BytesComprimidos, long BytesLidos, TipoConteudo Tipo);

/// <summary>
/// Regras de segurança dos uploads (funções puras): tipo pelo conteúdo, nome saneado, zip sem bombas nem caminhos.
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

    /// <summary>Exige um dos tipos aceites. Xlsx tem uma mensagem própria: passa pelo extractor Python.</summary>
    public static void Exigir(TipoConteudo tipo, params TipoConteudo[] aceites)
    {
        if (aceites.Contains(tipo)) return;
        if (tipo == TipoConteudo.Xlsx)
            throw new ValidacaoException("XLSX_PELO_EXTRACTOR", "ficheiro",
                "Ficheiros xlsx não entram directamente: converta-os com tools/extrair_para_canonico.py e envie o CSV canónico.");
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

    /// <summary>Caminho de uma entrada de zip que tenta sair da pasta (../, absoluto, unidade C:).</summary>
    public static bool CaminhoPerigoso(string nomeEntrada)
    {
        var n = nomeEntrada.Replace('\\', '/');
        return n.StartsWith('/') || (n.Length > 1 && n[1] == ':') || n.Split('/').Any(p => p == "..") || n.Contains('\0');
    }

    /// <summary>
    /// Percorre o zip sem extrair para disco, lendo cada entrada para contar os bytes reais (não os declarados).
    /// Recusa: demasiadas entradas, caminhos perigosos, zips dentro de zips, razão de compressão ou total descomprimido acima do limite.
    /// <paramref name="aoLer"/> recebe cada entrada aceite (o stream é só de leitura e fecha-se a seguir).
    /// </summary>
    public static async Task<IReadOnlyList<EntradaZip>> PercorrerZipAsync(Stream zip, OpcoesUploads o,
        Func<EntradaZip, Stream, Task>? aoLer, CancellationToken ct)
    {
        ZipArchive arquivo;
        try { arquivo = new ZipArchive(zip, ZipArchiveMode.Read, leaveOpen: true); }
        catch (InvalidDataException) { throw new ValidacaoException("ZIP_INVALIDO", "ficheiro", "O zip está corrompido ou incompleto."); }
        using var _ = arquivo;
        var ficheiros = arquivo.Entries.Where(e => !e.FullName.EndsWith('/')).ToList();
        if (ficheiros.Count > o.MaxFicheirosZip)
            throw new ValidacaoException("ZIP_DEMASIADOS_FICHEIROS", "ficheiro", $"O zip tem {ficheiros.Count} ficheiros; o máximo é {o.MaxFicheirosZip}.");
        var perigosos = ficheiros.Where(e => CaminhoPerigoso(e.FullName)).Select(e => e.FullName).ToList();
        if (perigosos.Count > 0)
            throw new ValidacaoException("ZIP_CAMINHO_INVALIDO", "ficheiro",
                $"Entradas que saem da pasta do zip (path traversal): {string.Join(", ", perigosos.Take(5))}.");

        var lista = new List<EntradaZip>();
        long total = 0;
        var buffer = new byte[81920];
        foreach (var e in ficheiros.Where(e => !Ignorar(e.FullName)))
        {
            ct.ThrowIfCancellationRequested();
            var limiteEntrada = Math.Max(e.CompressedLength, 1) * o.MaxRazaoCompressao;
            await using var s = e.Open();
            var amostra = new byte[4096];
            var nAmostra = await LerAteAsync(s, amostra, ct);
            long lidos = nAmostra;
            var tipo = Detectar(amostra.AsSpan(0, nAmostra));
            if (tipo is TipoConteudo.Zip or TipoConteudo.Xlsx)
                throw new ValidacaoException("ZIP_ANINHADO", "ficheiro", $"\"{e.FullName}\": zips dentro de zips não são aceites.");
            if (aoLer is null)
            {
                int n;
                while ((n = await s.ReadAsync(buffer, ct)) > 0)
                {
                    lidos += n;
                    Limites(e.FullName, lidos, total + lidos, limiteEntrada, o);
                }
            }
            Limites(e.FullName, lidos, total + lidos, limiteEntrada, o);
            var pasta = Path.GetDirectoryName(e.FullName.Replace('\\', '/'))?.Replace('\\', '/') ?? "";
            var entrada = new EntradaZip(NomeSeguro(e.Name, o.MaxComprimentoNome), pasta.Split('/').LastOrDefault() ?? "", e.CompressedLength, lidos, tipo);
            if (aoLer is not null)
            {
                // Conta o que o consumidor lê; corta se passar dos limites.
                await using var contador = new StreamContado(new ConcatStream(amostra.AsMemory(0, nAmostra), s),
                    n => Limites(e.FullName, n, total + n, limiteEntrada, o));
                await aoLer(entrada, contador);
                lidos = contador.Lidos;
                entrada = entrada with { BytesLidos = lidos };
            }
            total += lidos;
            lista.Add(entrada);
        }
        return lista;
    }

    /// <summary>Lixo comum de sistemas (macOS, Windows): ignora-se, não conta como ficheiro.</summary>
    public static bool Ignorar(string nome) =>
        nome.StartsWith("__MACOSX/", StringComparison.Ordinal) || nome.EndsWith(".DS_Store", StringComparison.Ordinal)
        || nome.EndsWith("Thumbs.db", StringComparison.OrdinalIgnoreCase) || Path.GetFileName(nome).StartsWith("._", StringComparison.Ordinal);

    private static void Limites(string nome, long lidosEntrada, long total, long limiteEntrada, OpcoesUploads o)
    {
        if (lidosEntrada > limiteEntrada)
            throw new ValidacaoException("ZIP_BOMBA", "ficheiro",
                $"\"{nome}\" descomprime mais de {o.MaxRazaoCompressao}× o tamanho comprimido: recusado (zip bomb).");
        if (total > o.MaxBytesDescomprimidos)
            throw new ValidacaoException("ZIP_GRANDE_DEMAIS", "ficheiro",
                $"O conteúdo descomprimido passa {o.MaxBytesDescomprimidos} bytes: recusado.");
    }

    private static async Task<int> LerAteAsync(Stream s, byte[] destino, CancellationToken ct)
    {
        var total = 0;
        int n;
        while (total < destino.Length && (n = await s.ReadAsync(destino.AsMemory(total), ct)) > 0) total += n;
        return total;
    }
}

/// <summary>Lê primeiro um bloco em memória e depois o resto de um stream.</summary>
internal sealed class ConcatStream(ReadOnlyMemory<byte> inicio, Stream resto) : Stream
{
    private ReadOnlyMemory<byte> _inicio = inicio;
    public override bool CanRead => true;
    public override bool CanSeek => false;
    public override bool CanWrite => false;
    public override long Length => throw new NotSupportedException();
    public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
    public override void Flush() { }
    public override int Read(byte[] buffer, int offset, int count) => ReadAsync(buffer.AsMemory(offset, count)).AsTask().GetAwaiter().GetResult();
    public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken ct = default)
    {
        if (_inicio.Length > 0)
        {
            var n = Math.Min(buffer.Length, _inicio.Length);
            _inicio[..n].CopyTo(buffer);
            _inicio = _inicio[n..];
            return n;
        }
        return await resto.ReadAsync(buffer, ct);
    }
    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
    public override void SetLength(long value) => throw new NotSupportedException();
    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
}

/// <summary>Conta os bytes lidos e chama a verificação a cada leitura.</summary>
public sealed class StreamContado(Stream interior, Action<long> verificar) : Stream
{
    public long Lidos { get; private set; }
    public override bool CanRead => true;
    public override bool CanSeek => false;
    public override bool CanWrite => false;
    public override long Length => throw new NotSupportedException();
    public override long Position { get => Lidos; set => throw new NotSupportedException(); }
    public override void Flush() { }
    public override int Read(byte[] buffer, int offset, int count)
    {
        var n = interior.Read(buffer, offset, count);
        Lidos += n; verificar(Lidos);
        return n;
    }
    public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken ct = default)
    {
        var n = await interior.ReadAsync(buffer, ct);
        Lidos += n; verificar(Lidos);
        return n;
    }
    public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken ct) => ReadAsync(buffer.AsMemory(offset, count), ct).AsTask();
    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
    public override void SetLength(long value) => throw new NotSupportedException();
    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
}
