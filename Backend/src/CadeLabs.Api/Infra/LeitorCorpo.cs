using CadeLabs.Application.Configuracao;
using CadeLabs.Application.Uploads;
using CadeLabs.Domain.Exceptions;

namespace CadeLabs.Api.Infra;

/// <summary>Lê o texto de um pedido (CSV de parâmetros, GeoJSON de camadas) com as defesas de upload.</summary>
public static class LeitorCorpo
{
    /// <summary>Ficheiro do pedido: campo "ficheiro" de um multipart ou o corpo inteiro.</summary>
    public static async Task<(string Nome, byte[] Conteudo)> LerCorpoAsync(HttpRequest request, CancellationToken ct)
    {
        var opcoes = request.HttpContext.RequestServices.GetRequiredService<OpcoesUploads>();
        using var ms = new MemoryStream();
        string nome;
        if (request.HasFormContentType)
        {
            var form = await request.ReadFormAsync(ct);
            var ficheiro = form.Files.GetFile("ficheiro") ?? form.Files.FirstOrDefault()
                ?? throw new ValidacaoException("FICHEIRO_EM_FALTA", "ficheiro", "Envie o ficheiro no campo \"ficheiro\".");
            if (ficheiro.Length > opcoes.MaxBytes)
                throw new ValidacaoException("FICHEIRO_GRANDE_DEMAIS", "ficheiro", $"O ficheiro passa o máximo de {opcoes.MaxBytes} bytes.");
            await ficheiro.CopyToAsync(ms, ct);
            nome = ficheiro.FileName;
        }
        else
        {
            await request.Body.CopyToAsync(ms, ct);
            var json = request.ContentType?.Contains("json", StringComparison.OrdinalIgnoreCase) == true;
            nome = json ? "observacoes.json" : "observacoes.csv";
        }
        // Verificação pelo conteúdo, não pela extensão: estes endpoints só lêem texto (CSV, JSON, GeoJSON).
        var tipo = VerificacaoUpload.Detectar(ms.GetBuffer().AsSpan(0, (int)Math.Min(ms.Length, 4096)),
            () => ZipEXlsx(ms));
        if (tipo is TipoConteudo.Binario or TipoConteudo.Zip
            or TipoConteudo.Xlsx)
            VerificacaoUpload.Exigir(tipo, TipoConteudo.Csv,
                TipoConteudo.Json, TipoConteudo.GeoJson);
        return (VerificacaoUpload.NomeSeguro(nome, opcoes.MaxComprimentoNome), ms.ToArray());
    }

    private static bool ZipEXlsx(MemoryStream ms)
    {
        try
        {
            ms.Position = 0;
            using var z = new System.IO.Compression.ZipArchive(ms, System.IO.Compression.ZipArchiveMode.Read, leaveOpen: true);
            return z.Entries.Any(e => e.FullName == "[Content_Types].xml") && z.Entries.Any(e => e.FullName.StartsWith("xl/", StringComparison.Ordinal));
        }
        catch (InvalidDataException) { return false; }
    }
}
