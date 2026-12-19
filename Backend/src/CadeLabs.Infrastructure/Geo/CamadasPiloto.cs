using System.IO.Compression;
using System.Text.Json;
using CadeLabs.Application.Configuracao;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Models;
using CadeLabs.Domain.Enums;
using CadeLabs.Infrastructure.Persistence.Seed;

namespace CadeLabs.Infrastructure.Geo;

/// <summary>Camadas do piloto em Backend/dados (geradas por tools/chirps_celulas.py e tools/ggpen_prep.py), lidas uma vez, na primeira consulta.</summary>
public sealed class CamadasPiloto(OpcoesCobertura opcoes, IGeoService geo) : ICamadasPiloto
{
    private readonly Lazy<Grelha> _chirps = new(() => Grelha.Ler(Ficheiro(opcoes, "chirps_mensal_celulas.bin.gz")));
    private readonly Lazy<Grelha> _relevo = new(() => Grelha.Ler(Ficheiro(opcoes, "relevo_piloto.bin.gz")));
    private readonly Lazy<(IReadOnlyList<FeatureGeo> Features, HashSet<string> SoProvincia)> _limites = new(() => Camada(opcoes, geo, "limites_piloto.geojson"));
    private readonly Lazy<(IReadOnlyList<FeatureGeo> Features, HashSet<string> SoProvincia)> _mascara = new(() => Camada(opcoes, geo, "mascara_agricola.geojson"));
    private readonly Lazy<(IReadOnlyList<FeatureGeo> Features, HashSet<string> SoProvincia)> _aptidao = new(() => Camada(opcoes, geo, "aptidao_milho.geojson"));

    public string VersaoChirps => _chirps.Value.Cabecalho.Versao;

    public decimal? ChuvaMensal(double latitude, double longitude, int ano, int mes)
    {
        var g = _chirps.Value;
        return ano < g.Cabecalho.AnoInicio || ano > g.Cabecalho.AnoFim ? null : g.Valor((ano - g.Cabecalho.AnoInicio) * 12 + mes - 1, latitude, longitude);
    }

    public double? Altitude(double latitude, double longitude) => (double?)_relevo.Value.Valor(0, latitude, longitude);

    public Provincia? ProvinciaEm(double latitude, double longitude) => Provincia(geo.Encontrar(_limites.Value.Features, latitude, longitude));

    public PoligonoMascara? AreaAgricola(double latitude, double longitude)
    {
        // A província vem do limite: perto da fronteira os polígonos da máscara podem sobrepor-se.
        var f = geo.Encontrar(_mascara.Value.Features, latitude, longitude);
        return Provincia(f) is not { } p ? null
            : new PoligonoMascara(p, Numero(f!, "areaHa"), (int)Numero(f!, "ano"), _mascara.Value.SoProvincia.Contains(p.ToString()));
    }

    public string? AptidaoMilho(double latitude, double longitude) =>
        geo.Encontrar(_aptidao.Value.Features, latitude, longitude)?.Propriedades.GetValueOrDefault("classe");

    private static Provincia? Provincia(FeatureGeo? f) => Enum.TryParse<Provincia>(f?.Propriedades.GetValueOrDefault("provincia"), out var p) ? p : null;

    private static decimal Numero(FeatureGeo f, string campo) =>
        decimal.TryParse(f.Propriedades.GetValueOrDefault(campo), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var v) ? v : 0m;

    private static string Ficheiro(OpcoesCobertura opcoes, string nome)
    {
        var pasta = ZonasGeograficasSeed.LocalizarPasta(opcoes.PastaDados) ?? throw new FileNotFoundException("Pasta dos dados de referência não encontrada.");
        var f = Path.Combine(pasta, nome);
        return File.Exists(f) ? f : throw new FileNotFoundException($"Falta {nome} em dados/. Gere-o com os scripts de tools/ (ver tools/README.md).");
    }

    private static (IReadOnlyList<FeatureGeo>, HashSet<string>) Camada(OpcoesCobertura opcoes, IGeoService geo, string nome)
    {
        var texto = File.ReadAllText(Ficheiro(opcoes, nome));
        var lido = geo.LerGeoJson(texto);
        if (lido.Erros.Count > 0) throw new InvalidDataException($"{nome}: {string.Join(" ", lido.Erros.SelectMany(e => e.Value))}");
        using var d = JsonDocument.Parse(texto);
        var so = d.RootElement.TryGetProperty("soProvincia", out var s) ? s.EnumerateArray().Select(x => x.GetString()!).ToHashSet() : [];
        return (lido.Features, so);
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
