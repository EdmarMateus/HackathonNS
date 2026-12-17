using System.Text.Json;
using System.Text.Json.Nodes;
using CadeLabs.Application.Contratos;
using Json.Schema;

namespace CadeLabs.Tests;

/// <summary>
/// A verificação rápida de observacao_v1 (F4) nunca aceita o que o esquema recusa, e acompanha o esquema: se este ganhar ou
/// perder propriedades, o teste falha até a classe ser revista.
/// </summary>
public class ValidacaoRapidaObservacaoTests
{
    private static readonly JsonSchema Esquema = JsonSchema.FromText(ContratoObservacaoV1.TextoEsquema(ContratoObservacaoV1.NomeContrato));

    private static bool PeloEsquema(JsonNode d) => Esquema.Evaluate(d, new EvaluationOptions { OutputFormat = OutputFormat.Flag }).IsValid;

    private static JsonObject Base(Random r)
    {
        var mm = r.NextDouble() < 0.1 ? null : (decimal?)Math.Round((decimal)(r.NextDouble() * 80), 1);
        return new JsonObject
        {
            ["fonte"] = "NOSSA_ESTACOES",
            ["versaoConjunto"] = "nossa-m1",
            ["local"] = new JsonObject
            {
                ["tipo"] = "Estacao", ["codigo"] = "NOSSA_ESTACOES:HUILA_LUBANGO",
                ["latitude"] = -14.9 + r.NextDouble(), ["longitude"] = 13.5 + r.NextDouble(),
                ["altitude"] = r.NextDouble() < 0.5 ? null : JsonValue.Create(1700.0)
            },
            ["inicio"] = "1991-01-01T00:00:00Z",
            ["fim"] = "1991-01-02T00:00:00Z",
            ["granularidade"] = "Diaria",
            ["milimetros"] = mm is { } v ? JsonValue.Create(v) : null,
            ["qualidade"] = mm is null ? "EmFalta" : "Preliminar",
            ["hashBruto"] = new string('a', 64),
            ["valorBruto"] = mm?.ToString(System.Globalization.CultureInfo.InvariantCulture),
            ["unidadeOriginal"] = "mm",
            ["codigoFalta"] = mm is null ? "" : null,
            ["linhaOrigem"] = "linha 2"
        };
    }

    private static readonly Func<Random, JsonNode?>[] Valores =
    [
        _ => null, _ => "", _ => "x", _ => new string('y', 41), _ => new string('z', 81), _ => "ção", _ => "Diaria", _ => "EmFalta",
        _ => "Celula", _ => "real", _ => "outra", _ => JsonValue.Create(-1.0), _ => JsonValue.Create(0), _ => JsonValue.Create(91.0),
        _ => JsonValue.Create(-181m), _ => JsonValue.Create(12.5m), _ => JsonValue.Create(true), _ => new JsonArray(), _ => new JsonObject(),
        _ => "1991-13-01T00:00:00Z", _ => "1991-01-01 00:00:00", _ => "1991-01-01T00:00:00Z", _ => new string('A', 64), _ => new string('f', 64),
        r => JsonValue.Create(r.NextDouble() * 400 - 200)
    ];

    [Fact]
    public void NuncaAceitaOQueOEsquemaRecusa_EmDocumentosGerados()
    {
        var r = new Random(20261217);
        int aceitesRapido = 0, validosEsquema = 0;
        for (var i = 0; i < 4000; i++)
        {
            var d = Base(r);
            var mutacoes = i % 4 == 0 ? 0 : r.Next(1, 4);
            for (var m = 0; m < mutacoes; m++)
            {
                var alvo = r.NextDouble() < 0.3 && d["local"] is JsonObject lo ? lo : d;
                var chaves = alvo.Select(kv => kv.Key).ToList();
                switch (r.Next(4))
                {
                    case 0: alvo.Remove(chaves[r.Next(chaves.Count)]); break;
                    case 1: alvo["extra"] = "x"; break;
                    default: alvo[chaves[r.Next(chaves.Count)]] = Valores[r.Next(Valores.Length)](r); break;
                }
            }
            var copia = JsonNode.Parse(d.ToJsonString())!;
            var rapido = ValidacaoRapidaObservacaoV1.Valido(d);
            var esquema = PeloEsquema(copia);
            if (rapido) Assert.True(esquema, $"A verificação rápida aceitou o que o esquema recusa: {d.ToJsonString()}");
            if (rapido) aceitesRapido++;
            if (esquema) validosEsquema++;
        }
        // Útil: aceita quase todos os válidos (os de fora seguem para o esquema).
        Assert.True(aceitesRapido >= validosEsquema * 0.8, $"rápido {aceitesRapido} de {validosEsquema} válidos");
    }

    [Fact]
    public void ConheceExactamenteAsPropriedadesDoEsquema()
    {
        var s = JsonNode.Parse(ContratoObservacaoV1.TextoEsquema(ContratoObservacaoV1.NomeContrato))!;
        var props = s["properties"]!.AsObject().Select(kv => kv.Key).ToHashSet();
        var local = s["properties"]!["local"]!["properties"]!.AsObject().Select(kv => kv.Key).ToHashSet();
        Assert.True(props.SetEquals(ValidacaoRapidaObservacaoV1.Propriedades), "observacao_v1 mudou: rever ValidacaoRapidaObservacaoV1.");
        Assert.True(local.SetEquals(ValidacaoRapidaObservacaoV1.PropriedadesLocal), "observacao_v1.local mudou: rever ValidacaoRapidaObservacaoV1.");
        Assert.Equal(JsonValueKind.Object, JsonSerializer.SerializeToElement(s).ValueKind);
    }
}
