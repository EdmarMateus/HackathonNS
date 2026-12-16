using System.Text.Json;
using CadeLabs.Domain.Catalogos;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Infrastructure.Geo;
using Microsoft.EntityFrameworkCore;

namespace CadeLabs.Infrastructure.Persistence.Seed;

/// <summary>
/// Zonas de nível província (Lei 14/24). Os nomes vêm de dados/provincias-lei-14-24.txt e as geometrias de
/// dados/angola-provincias.geojson, lidos em tempo de execução (nunca embutidos no código). Idempotente: cria as zonas que faltam
/// e só actualiza a geometria quando o ficheiro mudou. Uma Feature que se aplica a mais de uma província (ex.: "Cuando Cubango")
/// não se partilha: essas províncias ficam sem geometria e o mapa mostra o centroide.
/// </summary>
public static class ZonasGeograficasSeed
{
    public const string FicheiroNomes = "provincias-lei-14-24.txt";
    public const string FicheiroLimites = "angola-provincias.geojson";
    public const string FonteLimites = "geoBoundaries gbOpen ADM1, CC BY 4.0";
    public const string Licenca = "CC BY 4.0";
    public const string CentroideAproximado = "aproximado, a confirmar";

    /// <summary>Procura a pasta dos dados: o caminho dado, ou subindo a partir da aplicação e da pasta actual (dados/ ou Backend/dados/).</summary>
    public static string? LocalizarPasta(string pasta)
    {
        if (Path.IsPathRooted(pasta)) return File.Exists(Path.Combine(pasta, FicheiroNomes)) ? pasta : null;
        foreach (var inicio in new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory() })
        {
            for (var d = new DirectoryInfo(inicio); d is not null; d = d.Parent)
                foreach (var c in new[] { Path.Combine(d.FullName, pasta), Path.Combine(d.FullName, "Backend", pasta) })
                    if (File.Exists(Path.Combine(c, FicheiroNomes))) return c;
        }
        return null;
    }

    /// <summary>Devolve os avisos da importação (para o log). Sem a pasta não cria nada.</summary>
    public static async Task<IReadOnlyList<string>> SeedAsync(AppDbContext context, string? pasta, CancellationToken ct)
    {
        var avisos = new List<string>();
        if (pasta is null)
        {
            avisos.Add($"Pasta dos dados não encontrada ({FicheiroNomes}): zonas geográficas não importadas.");
            return avisos;
        }

        var zonas = await context.ZonasGeograficas.ToListAsync(ct);
        foreach (var nome in (await File.ReadAllLinesAsync(Path.Combine(pasta, FicheiroNomes), ct)).Select(l => l.Trim()).Where(l => l.Length > 0))
        {
            var p = CatalogoProvincias.Ler(nome);
            if (p is null) { avisos.Add($"\"{nome}\" não é uma província conhecida do enum Provincia: ignorada."); continue; }
            if (zonas.Any(z => z.Provincia == p)) continue;
            var info = CatalogoProvincias.Obter(p.Value);
            var zona = new ZonaGeografica
            {
                Codigo = p.Value.ToString(), Nome = nome, Nivel = NivelZona.Provincia, Provincia = p,
                CentroideLatitude = info.Latitude, CentroideLongitude = info.Longitude,
                CentroideOrigem = $"Capital provincial: {info.Capital} (ponto de referência do catálogo de províncias)"
            };
            context.ZonasGeograficas.Add(zona);
            zonas.Add(zona);
        }

        var limites = Path.Combine(pasta, FicheiroLimites);
        if (!File.Exists(limites))
            avisos.Add($"{FicheiroLimites} não encontrado: as zonas ficam sem geometria (o mapa mostra os centroides).");
        else
            avisos.AddRange(ImportarGeometrias(await File.ReadAllTextAsync(limites, ct), zonas));

        await context.SaveChangesAsync(ct);
        return avisos;
    }

    /// <summary>Liga cada Feature às zonas pelo nome (propriedade aplicaA). Só uma província por Feature; nunca se partilha um polígono.</summary>
    public static IReadOnlyList<string> ImportarGeometrias(string geoJson, IReadOnlyList<ZonaGeografica> zonas)
    {
        var avisos = new List<string>();
        var geo = new GeoServicePlano();
        using var doc = JsonDocument.Parse(geoJson);
        foreach (var f in doc.RootElement.GetProperty("features").EnumerateArray())
        {
            var props = f.GetProperty("properties");
            var nomeFeature = props.TryGetProperty("shapeName", out var sn) ? sn.GetString() : "?";
            var aplica = props.TryGetProperty("aplicaA", out var a) && a.ValueKind == JsonValueKind.Array
                ? a.EnumerateArray().Select(x => x.GetString() ?? "").ToList() : [];
            if (aplica.Count != 1)
            {
                avisos.Add($"Polígono \"{nomeFeature}\" aplica-se a {aplica.Count} províncias ({string.Join(", ", aplica)}): não se partilha; ficam sem geometria.");
                continue;
            }
            var p = CatalogoProvincias.Ler(aplica[0]);
            var zona = zonas.FirstOrDefault(z => p is not null && z.Provincia == p);
            if (zona is null) { avisos.Add($"Polígono \"{nomeFeature}\": sem zona para \"{aplica[0]}\"."); continue; }

            var geometria = f.GetProperty("geometry").GetRawText();
            var leitura = geo.LerGeoJson(geometria);
            if (leitura.Erros.Count > 0 || leitura.Features.Count == 0)
            {
                avisos.Add($"Polígono \"{nomeFeature}\" inválido: {string.Join(" ", leitura.Erros.SelectMany(e => e.Value))}");
                continue;
            }
            var anterior = props.TryGetProperty("limiteAnterior2024", out var la) && la.ValueKind == JsonValueKind.True;
            if (zona.GeometriaGeoJson == geometria && zona.LimiteAnterior2024 == anterior && zona.FonteLimites == FonteLimites) continue;
            zona.GeometriaGeoJson = geometria;
            zona.LimiteAnterior2024 = anterior;
            zona.FonteLimites = FonteLimites;
            zona.Licenca = Licenca;
        }
        return avisos;
    }
}
