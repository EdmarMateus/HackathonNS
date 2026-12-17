using CadeLabs.Application.Configuracao;
using CadeLabs.Application.Services;
using CadeLabs.Domain.Exceptions;

namespace CadeLabs.Api.Infra;

/// <summary>B3: lê o campo "ficheiro" de um multipart/form-data (e legenda, capturadoEm, latitude, longitude) sem passar do limite.</summary>
public static class LeitorAnexos
{
    /// <summary>Tecto do pedido inteiro (o limite por ficheiro, Campo:AnexoMaxBytes, aplica-se ao ler).</summary>
    public const long LimitePedido = 8 * 1024 * 1024;

    public static async Task<FicheiroAnexo> LerAsync(HttpRequest request, OpcoesCampo opcoes, CancellationToken ct)
    {
        if (!request.HasFormContentType)
            throw new ValidacaoException(AnexoService.TipoInvalido, "ficheiro", "Envie multipart/form-data com o campo \"ficheiro\".");
        var form = await request.ReadFormAsync(ct);
        var ficheiro = form.Files.GetFile("ficheiro")
                       ?? throw new ValidacaoException(AnexoService.TipoInvalido, "ficheiro", "Falta o campo \"ficheiro\".");
        if (form.Files.Count > 1)
            throw new ValidacaoException("ANEXO_INVALIDO", "ficheiro", "Envie um ficheiro por pedido.");
        if (ficheiro.Length > opcoes.AnexoMaxBytes)
            throw new PedidoDemasiadoGrandeException(AnexoService.Demasiado, "Ficheiro demasiado grande.",
                new Dictionary<string, string[]> { ["ficheiro"] = [$"Máximo {opcoes.AnexoMaxBytes / 1024} KB por ficheiro."] });
        using var ms = new MemoryStream((int)ficheiro.Length);
        await ficheiro.CopyToAsync(ms, ct);
        return new FicheiroAnexo(ficheiro.FileName, ms.ToArray(), form["legenda"].FirstOrDefault(),
            DateTime.TryParse(form["capturadoEm"].FirstOrDefault(), System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal, out var em) ? em : null,
            Numero(form["latitude"].FirstOrDefault()), Numero(form["longitude"].FirstOrDefault()));
    }

    private static double? Numero(string? s) =>
        double.TryParse(s, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var v) ? v : null;

    /// <summary>Cabeçalhos de segurança do download: nosniff, sem execução e só cache privada.</summary>
    public static void Cabecalhos(HttpResponse response)
    {
        response.Headers["X-Content-Type-Options"] = "nosniff";
        response.Headers["Content-Security-Policy"] = "default-src 'none'; sandbox";
        response.Headers.CacheControl = "private, max-age=300";
    }
}
