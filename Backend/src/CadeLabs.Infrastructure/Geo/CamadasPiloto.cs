using System.IO.Compression;
using System.Text.Json;
using CadeLabs.Application.Configuracao;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Models;
using CadeLabs.Domain.Catalogos;
using CadeLabs.Domain.Enums;
using CadeLabs.Infrastructure.Persistence.Seed;

namespace CadeLabs.Infrastructure.Geo;

/// <summary>Camadas do piloto em Backend/dados (geradas por tools/chirps_celulas.py e tools/ggpen_prep.py), lidas uma vez, na primeira consulta.</summary>
public sealed class CamadasPiloto(OpcoesCobertura opcoes, IGeoService geo) : ICamadasPiloto
{
    private readonly Lazy<Grelha> _chirps = new(() => Grelha.Ler(Ficheiro(opcoes, "chirps_mensal_celulas.bin.gz")));
    private readonly Lazy<Grelha> _relevo = new(() => Grelha.Ler(Ficheiro(opcoes, "relevo_piloto.bin.gz")));
    private readonly Lazy<Grelha> _ndvi = new(() => Grelha.Ler(Ficheiro(opcoes, "ndvi_huila.bin.gz")));
    private readonly Lazy<IReadOnlyList<FeatureGeo>> _limites = new(() => Camada(opcoes, geo, "limites_piloto.geojson").Features);
    private readonly IReadOnlyDictionary<Cultura, Lazy<(IReadOnlyList<FeatureGeo> Features, IReadOnlyDictionary<string, decimal> Pct)>> _aptidao =
        CatalogoCulturas.Suportadas.ToDictionary(c => c, c => new Lazy<(IReadOnlyList<FeatureGeo>, IReadOnlyDictionary<string, decimal>)>(
            () => Camada(opcoes, geo, $"aptidao_{c.ToString().ToLowerInvariant()}.geojson")));
    private readonly Lazy<IReadOnlyList<CamadaAgroclima>> _agroclima = new(() => JsonSerializer.Deserialize<FicheiroAgroclima>(
        File.ReadAllText(Ficheiro(opcoes, "agroclima_ggpn.json")), Json)!.Camadas);
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() } };

    private readonly Lazy<IReadOnlyList<CamadaGgpnResponse>> _manifesto = new(() => JsonSerializer.Deserialize<FicheiroManifesto>(
        File.ReadAllText(Ficheiro(opcoes, "camadas_ggpn.json")), Json)!.Camadas);

    public string VersaoChirps => _chirps.Value.Cabecalho.Versao;
    public (int Inicio, int Fim) AnosChirps => (_chirps.Value.Cabecalho.AnoInicio, _chirps.Value.Cabecalho.AnoFim);
    public IReadOnlyList<CamadaGgpnResponse> CamadasGgpn => _manifesto.Value;

    public decimal? ChuvaMensal(double latitude, double longitude, int ano, int mes)
    {
        var g = _chirps.Value;
        return ano < g.Cabecalho.AnoInicio || ano > g.Cabecalho.AnoFim ? null : g.Valor((ano - g.Cabecalho.AnoInicio) * 12 + mes - 1, latitude, longitude);
    }

    public double? Altitude(double latitude, double longitude) => (double?)_relevo.Value.Valor(0, latitude, longitude);

    private readonly Lazy<string> _limitesTexto = new(() => File.ReadAllText(Ficheiro(opcoes, "limites_piloto.geojson")));
    public string LimitesGeoJson => _limitesTexto.Value;

    public Provincia? ProvinciaEm(double latitude, double longitude) => Provincia(geo.Encontrar(_limites.Value, latitude, longitude));

    public AptidaoSolo? Aptidao(Cultura cultura, double latitude, double longitude) =>
        _aptidao.TryGetValue(cultura, out var camada) && geo.Encontrar(camada.Value.Features, latitude, longitude)?.Propriedades is { } p
            ? new AptidaoSolo(p.GetValueOrDefault("classe") ?? "", p.GetValueOrDefault("apto") == "true") : null;

    public decimal PctSoloApto(Cultura cultura, Provincia provincia) =>
        _aptidao.TryGetValue(cultura, out var camada) ? camada.Value.Pct.GetValueOrDefault(provincia.ToString()) : 0m;

    public (decimal Valor, int Ano)? NdviAnual(double latitude, double longitude) =>
        _ndvi.Value.Valor(0, latitude, longitude) is { } v ? (v, _ndvi.Value.Cabecalho.AnoInicio) : null;

    public IReadOnlyList<LeituraGgpn> Agroclima(double latitude, double longitude) =>
        _agroclima.Value.Select(c => (c, v: c.Valor(latitude, longitude))).Where(x => x.v is not null)
            .Select(x => new LeituraGgpn(x.c.Indicador, x.c.Ano, x.c.Mes, x.v!.Value)).ToList();

    private static Provincia? Provincia(FeatureGeo? f) => Enum.TryParse<Provincia>(f?.Propriedades.GetValueOrDefault("provincia"), out var p) ? p : null;

    private static string Ficheiro(OpcoesCobertura opcoes, string nome)
    {
        var pasta = ZonasGeograficasSeed.LocalizarPasta(opcoes.PastaDados) ?? throw new FileNotFoundException("Pasta dos dados de referência não encontrada.");
        var f = Path.Combine(pasta, nome);
        return File.Exists(f) ? f : throw new FileNotFoundException($"Falta {nome} em dados/. Gere-o com os scripts de tools/ (ver tools/README.md).");
    }

    private static (IReadOnlyList<FeatureGeo> Features, IReadOnlyDictionary<string, decimal> Pct) Camada(OpcoesCobertura opcoes, IGeoService geo, string nome)
    {
        var texto = File.ReadAllText(Ficheiro(opcoes, nome));
        var lido = geo.LerGeoJson(texto);
        if (lido.Erros.Count > 0) throw new InvalidDataException($"{nome}: {string.Join(" ", lido.Erros.SelectMany(e => e.Value))}");
        using var d = JsonDocument.Parse(texto);
        var pct = d.RootElement.TryGetProperty("pctAptaPorProvincia", out var s) ? s.EnumerateObject().ToDictionary(x => x.Name, x => x.Value.GetDecimal()) : [];
        return (lido.Features, pct);
    }

    private sealed record FicheiroManifesto(IReadOnlyList<CamadaGgpnResponse> Camadas);

    private sealed record FicheiroAgroclima(IReadOnlyList<CamadaAgroclima> Camadas);

    private sealed record CamadaAgroclima(IndicadorGgpn Indicador, int Ano, int Mes, double Norte, double Oeste, double Passo, int Linhas, int Colunas, decimal?[] Valores)
    {
        public decimal? Valor(double latitude, double longitude)
        {
            int linha = (int)Math.Floor((Norte - latitude) / Passo + 1e-9), coluna = (int)Math.Floor((longitude - Oeste) / Passo + 1e-9);
            return linha < 0 || coluna < 0 || linha >= Linhas || coluna >= Colunas ? null : Valores[linha * Colunas + coluna];
        }
    }

    public sealed record Cabecalho(string Versao, double Norte, double Oeste, double Passo, int Linhas, int Colunas, decimal Escala, short Falta, int AnoInicio = 0, int AnoFim = 0);

    /// <summary>Uma linha de cabeçalho JSON e valores int16 little-endian: [camada][linha][coluna], linha 0 a norte.</summary>
    internal sealed class Grelha
    {
        private short[] _dados = [];
        public Cabecalho Cabecalho { get; private init; } = null!;

        public static Grelha Ler(string ficheiro)
        {
            using var memoria = new MemoryStream();
            using (var gz = new GZipStream(File.OpenRead(ficheiro), CompressionMode.Decompress)) gz.CopyTo(memoria);
            var bytes = memoria.GetBuffer().AsSpan(0, (int)memoria.Length);
            var fim = bytes.IndexOf((byte)'\n');
            var c = JsonSerializer.Deserialize<Cabecalho>(bytes[..fim], new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
            var corpo = bytes[(fim + 1)..];
            var camadas = corpo.Length / 2 / (c.Linhas * c.Colunas);
            if (corpo.Length != camadas * c.Linhas * c.Colunas * 2 || camadas == 0) throw new InvalidDataException($"{Path.GetFileName(ficheiro)} está truncado.");
            var dados = new short[corpo.Length / 2];
            for (var i = 0; i < dados.Length; i++) dados[i] = System.Buffers.Binary.BinaryPrimitives.ReadInt16LittleEndian(corpo[(2 * i)..]);
            return new Grelha { _dados = dados, Cabecalho = c };
        }

        public decimal? Valor(int camada, double latitude, double longitude)
        {
            // A margem evita que 14,95 / 0,05 caia na célula vizinha por erro de vírgula flutuante.
            int linha = (int)Math.Floor((Cabecalho.Norte - latitude) / Cabecalho.Passo + 1e-9), coluna = (int)Math.Floor((longitude - Cabecalho.Oeste) / Cabecalho.Passo + 1e-9);
            if (linha < 0 || coluna < 0 || linha >= Cabecalho.Linhas || coluna >= Cabecalho.Colunas) return null;
            var i = (camada * Cabecalho.Linhas + linha) * Cabecalho.Colunas + coluna;
            return i >= _dados.Length || _dados[i] == Cabecalho.Falta ? null : _dados[i] * Cabecalho.Escala;
        }
    }
}
