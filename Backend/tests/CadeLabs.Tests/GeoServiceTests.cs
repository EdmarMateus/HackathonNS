using CadeLabs.Infrastructure.Geo;

namespace CadeLabs.Tests;

/// <summary>Ponto em polígono (ray casting) sem bibliotecas: buracos, MultiPolygon, fronteira, caixa e ordem [lon, lat].</summary>
public class GeoServiceTests
{
    private static readonly GeoServicePlano Geo = new();

    // Quadrado no Lubango, de 13,0 a 14,0 E e de −15,5 a −14,5 S, com um buraco de 13,4 a 13,6 E e −15,1 a −14,9 S.
    private const string ComBuraco = """
        { "type": "FeatureCollection", "features": [ { "type": "Feature", "properties": { "nome": "Perímetro A" },
          "geometry": { "type": "Polygon", "coordinates": [
            [[13.0,-15.5],[14.0,-15.5],[14.0,-14.5],[13.0,-14.5],[13.0,-15.5]],
            [[13.4,-15.1],[13.6,-15.1],[13.6,-14.9],[13.4,-14.9],[13.4,-15.1]] ] } } ] }
        """;

    private const string Multi = """
        { "type": "Feature", "properties": { "nome": "Dois blocos" }, "geometry": { "type": "MultiPolygon", "coordinates": [
          [[[13.0,-15.5],[13.5,-15.5],[13.5,-15.0],[13.0,-15.0],[13.0,-15.5]]],
          [[[15.5,-13.0],[16.0,-13.0],[16.0,-12.5],[15.5,-12.5],[15.5,-13.0]]] ] } }
        """;

    private static Application.Models.FeatureGeo Unica(string json)
    {
        var l = Geo.LerGeoJson(json);
        Assert.Empty(l.Erros);
        return Assert.Single(l.Features);
    }

    [Fact]
    public void PoligonoComBuraco_DentroDoBuracoEFora_NoAnelEDentro()
    {
        var f = Unica(ComBuraco);
        Assert.True(Geo.Contem(f, -14.7, 13.2));   // dentro do anel exterior
        Assert.False(Geo.Contem(f, -15.0, 13.5));  // dentro do buraco
        Assert.True(Geo.Contem(f, -15.0, 13.4));   // na fronteira do buraco: conta como dentro
        Assert.Equal("Perímetro A", f.Propriedades["nome"]);
    }

    [Fact]
    public void MultiPolygon_QualquerDasPartes()
    {
        var f = Unica(Multi);
        Assert.True(Geo.Contem(f, -15.2, 13.2));
        Assert.True(Geo.Contem(f, -12.7, 15.7));
        Assert.False(Geo.Contem(f, -14.0, 14.5)); // entre as duas partes
    }

    [Theory]
    [InlineData(-15.5, 13.5)] // aresta de baixo
    [InlineData(-14.5, 13.0)] // vértice
    [InlineData(-15.0, 14.0)] // aresta da direita
    public void PontoNaFronteira_ContaComoDentro(double lat, double lon) => Assert.True(Geo.Contem(Unica(ComBuraco), lat, lon));

    [Fact]
    public void PontoForaDaCaixa_EFora()
    {
        var f = Unica(ComBuraco);
        Assert.False(f.Caixa.Contem(-8.8, 13.2));
        Assert.False(Geo.Contem(f, -8.8, 13.2)); // Luanda
        Assert.Null(Geo.Encontrar([f], -8.8, 13.2));
    }

    [Fact]
    public void OrdemLonLatTrocada_DaAviso_ENaoEncontraOPonto()
    {
        // As mesmas coordenadas escritas como [lat, lon]: fora do intervalo de Angola tal como estão, dentro se trocadas.
        const string trocado = """
            { "type": "Polygon", "coordinates": [[[-15.5,13.0],[-15.5,14.0],[-14.5,14.0],[-14.5,13.0],[-15.5,13.0]]] }
            """;
        var l = Geo.LerGeoJson(trocado);
        Assert.Contains(l.Avisos, a => a.Contains("GEOJSON_ORDEM_SUSPEITA"));
        Assert.False(Geo.Contem(l.Features.Single(), -14.7, 13.2));
    }

    [Fact]
    public void AnelNaoFechado_EErro()
    {
        var l = Geo.LerGeoJson("""{ "type": "Polygon", "coordinates": [[[13.0,-15.5],[14.0,-15.5],[14.0,-14.5],[13.0,-14.5]]] }""");
        Assert.NotEmpty(l.Erros);
    }

    [Fact]
    public void SemPoligonos_EErro()
    {
        var l = Geo.LerGeoJson("""
            { "type": "FeatureCollection", "features": [ { "type": "Feature", "properties": {},
              "geometry": { "type": "Point", "coordinates": [13.5, -14.9] } } ] }
            """);
        Assert.Contains(l.Erros, e => e.Value.Any(m => m.Contains("GEOJSON_SEM_POLIGONOS")));
        Assert.NotEmpty(l.Avisos); // o ponto foi ignorado, com aviso
    }

    [Fact]
    public void Distancia_Haversine_LubangoHuambo()
    {
        var km = Geo.DistanciaKm(-14.9177, 13.4925, -12.7761, 15.7392);
        Assert.InRange(km, 330, 350);
    }
}
