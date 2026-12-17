using System.Collections.Concurrent;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using CadeLabs.Application.Configuracao;
using CadeLabs.Application.Contratos;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Models;
using CadeLabs.Application.Trabalhos;
using CadeLabs.Domain.Exceptions;

namespace CadeLabs.Infrastructure.Fontes;

/// <summary>
/// ERA5 do Copernicus pela API de arquivo da Open-Meteo (fecho dos dados, D7): precipitation_sum diária em mm, modelo era5,
/// sem chave, atraso de cerca de 5 dias. Só chama o host fixo <see cref="Host"/> (nunca um URL vindo de um utilizador), com
/// tempo limite, tentativas com espera crescente e cache por ponto e período. Os valores entram como "real" pelo contrato observacao_v1.
/// Atribuição: informação do Copernicus Climate Change Service (ERA5) e Open-Meteo (CC BY 4.0). Uso gratuito só não comercial.
/// </summary>
public class Era5OpenMeteoAdapter(HttpClient http, OpcoesFontesExternas opcoes) : IFonteClimaticaAdapter
{
    public const string Chave = "Era5OpenMeteo";
    public const string Host = "archive-api.open-meteo.com";
    /// <summary>Hosts permitidos (anti-SSRF): o pedido é recusado se o URI construído não for para um deles.</summary>
    public static readonly IReadOnlySet<string> HostsPermitidos = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { Host };
    public const string Atribuicao = "Contém informação modificada do Copernicus Climate Change Service (ERA5); dados servidos pela Open-Meteo (CC BY 4.0).";
    public const int MaxDiasPorPedido = 366;

    private static readonly ConcurrentDictionary<string, (DateTime Expira, string Corpo)> Cache = new();

    public string TipoAdapter => Chave;

    public static Uri Construir(double latitude, double longitude, DateOnly inicio, DateOnly fim) =>
        new($"https://{Host}/v1/archive?latitude={latitude.ToString("0.####", CultureInfo.InvariantCulture)}" +
            $"&longitude={longitude.ToString("0.####", CultureInfo.InvariantCulture)}" +
            $"&start_date={inicio:yyyy-MM-dd}&end_date={fim:yyyy-MM-dd}&daily=precipitation_sum&timezone=Africa%2FLuanda&models=era5");

    public async Task<LeituraFonte> LerAsync(PedidoLeitura pedido, CancellationToken ct)
    {
        if (pedido.Local is null || pedido.Inicio is null || pedido.Fim is null)
            throw new ValidacaoException("PEDIDO_INCOMPLETO", "localId", "O ERA5 precisa do local, do início e do fim.");
        var (inicio, fim) = (pedido.Inicio.Value, pedido.Fim.Value);
        if (fim < inicio || fim.DayNumber - inicio.DayNumber + 1 > MaxDiasPorPedido)
            throw new ValidacaoException("PERIODO_INVALIDO", "fim", $"Período inválido (no máximo {MaxDiasPorPedido} dias por pedido).");
        var uri = Construir(pedido.Local.Latitude, pedido.Local.Longitude, inicio, fim);
        var corpo = await ObterAsync(uri, ct);

        JsonNode? raiz;
        try { raiz = JsonNode.Parse(corpo); }
        catch (JsonException) { throw new ValidacaoException("RESPOSTA_INVALIDA", "era5", "A Open-Meteo devolveu uma resposta que não é JSON."); }
        var unidade = raiz?["daily_units"]?["precipitation_sum"]?.GetValue<string>();
        var dias = raiz?["daily"]?["time"]?.AsArray();
        var valores = raiz?["daily"]?["precipitation_sum"]?.AsArray();
        if (dias is null || valores is null || dias.Count != valores.Count)
            throw new ValidacaoException("RESPOSTA_INVALIDA", "era5", "A resposta da Open-Meteo não tem daily.time e daily.precipitation_sum alinhados.");
        if (unidade is not null && unidade != "mm")
            throw new ValidacaoException("UNIDADE_INESPERADA", "era5", $"Unidade {unidade}: esperava mm.");

        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(corpo))).ToLowerInvariant();
        var codigoFonte = pedido.Fonte?.Codigo ?? CadeLabs.Domain.Catalogos.CatalogoFontes.Era5;
        var local = pedido.Local;
        var documentos = new List<DocumentoObservacao>();
        for (var i = 0; i < dias.Count; i++)
        {
            if (!DateOnly.TryParseExact(dias[i]?.GetValue<string>(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var dia)) continue;
            decimal? mm = valores[i] is { } v ? Math.Max(0m, v.GetValue<decimal>()) : null;
            var ini = dia.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            documentos.Add(new DocumentoObservacao(new JsonObject
            {
                ["fonte"] = codigoFonte,
                ["versaoConjunto"] = "era5-openmeteo",
                ["local"] = new JsonObject
                {
                    ["tipo"] = local.Tipo.ToString(), ["codigo"] = local.Codigo, ["latitude"] = local.Latitude, ["longitude"] = local.Longitude,
                    ["altitude"] = local.Altitude
                },
                ["inicio"] = ContratoObservacaoV1.Formatar(ini),
                ["fim"] = ContratoObservacaoV1.Formatar(ini.AddDays(1)),
                ["granularidade"] = "Diaria",
                ["milimetros"] = mm is { } m ? JsonValue.Create(m) : null,
                ["qualidade"] = mm is null ? "EmFalta" : "Preliminar",
                ["hashBruto"] = hash,
                ["unidadeOriginal"] = "mm",
                ["origemDados"] = "real"
            }, $"{local.Codigo} {dia:yyyy-MM-dd}"));
        }
        return new LeituraFonte(ContratoObservacaoV1.NomeContrato, documentos, new Dictionary<string, string[]>());
    }

    private async Task<string> ObterAsync(Uri uri, CancellationToken ct)
    {
        if (!HostsPermitidos.Contains(uri.Host) || uri.Scheme != Uri.UriSchemeHttps)
            throw new ValidacaoException("HOST_NAO_PERMITIDO", "era5", $"Host {uri.Host} fora da lista de permitidos.");
        var chave = uri.ToString();
        if (Cache.TryGetValue(chave, out var c) && c.Expira > DateTime.UtcNow) return c.Corpo;

        Exception? ultima = null;
        for (var tentativa = 1; tentativa <= Math.Max(1, opcoes.Tentativas); tentativa++)
        {
            using var limite = CancellationTokenSource.CreateLinkedTokenSource(ct);
            limite.CancelAfter(TimeSpan.FromSeconds(Math.Max(1, opcoes.TimeoutSegundos)));
            try
            {
                using var resposta = await http.GetAsync(uri, limite.Token);
                if ((int)resposta.StatusCode is 429 or >= 500)
                    throw new HttpRequestException($"Open-Meteo respondeu {(int)resposta.StatusCode}.");
                if (!resposta.IsSuccessStatusCode)
                    throw new ValidacaoException("FONTE_EXTERNA_RECUSOU", "era5", $"Open-Meteo respondeu {(int)resposta.StatusCode}.");
                var corpo = await resposta.Content.ReadAsStringAsync(limite.Token);
                Cache[chave] = (DateTime.UtcNow.AddMinutes(Math.Max(0, opcoes.CacheMinutos)), corpo);
                return corpo;
            }
            catch (Exception e) when (e is HttpRequestException or TaskCanceledException && !ct.IsCancellationRequested)
            {
                ultima = e;
                if (tentativa < opcoes.Tentativas)
                    await Task.Delay(EsperaCrescente.Calcular(tentativa, 1, 8), ct);
            }
        }
        throw new ValidacaoException("FONTE_EXTERNA_INDISPONIVEL", "era5",
            $"A Open-Meteo não respondeu depois de {opcoes.Tentativas} tentativas ({ultima?.Message}).");
    }

    /// <summary>Só para testes: limpa a cache partilhada.</summary>
    public static void LimparCache() => Cache.Clear();
}

/// <summary>
/// Ligação directa ao Climate Data Store do Copernicus (opcional, NÃO implementada): só a interface. Precisa de uma chave CDS
/// (OpcoesFontesExternas.CopernicusCdsChave, nunca no código); sem chave fica desactivada.
/// </summary>
public interface IClienteCopernicusCds
{
    bool Activo { get; }
    Task<string> PedirPrecipitacaoEra5Async(double latitude, double longitude, DateOnly inicio, DateOnly fim, CancellationToken ct);
}
