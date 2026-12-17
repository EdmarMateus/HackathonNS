using System.Text.Json;
using System.Text.Json.Nodes;

namespace CadeLabs.Application.Contratos;

/// <summary>
/// Verificação rápida e conservadora de um documento observacao_v1 (importação por ficheiro, F4). A avaliação JSON Schema
/// custava ~0,7 ms por documento (cerca de 9 s num ficheiro de 12 700 linhas).
/// <para>Regra: <see cref="Valido"/> só devolve true quando o documento cumpre de certeza o esquema. Na dúvida (tipo numérico
/// desconhecido, texto fora de ASCII perto do limite, propriedade nova) devolve false e quem chama avalia com o esquema completo.
/// Por isso nunca aceita o que o esquema recusa. Os testes comparam os dois em documentos gerados e falham se o esquema ganhar ou
/// perder propriedades sem esta classe as conhecer.</para>
/// </summary>
public static class ValidacaoRapidaObservacaoV1
{
    /// <summary>Propriedades do documento que esta classe conhece (iguais às do esquema; verificado em teste).</summary>
    public static readonly IReadOnlySet<string> Propriedades = new HashSet<string>
    {
        "fonte", "versaoConjunto", "local", "inicio", "fim", "granularidade", "milimetros", "qualidade", "hashBruto",
        "valorBruto", "unidadeOriginal", "codigoFalta", "linhaOrigem", "origemDados"
    };

    public static readonly IReadOnlySet<string> PropriedadesLocal = new HashSet<string> { "tipo", "codigo", "latitude", "longitude", "altitude" };

    private static readonly string[] Obrigatorias = ["fonte", "versaoConjunto", "local", "inicio", "fim", "granularidade", "milimetros", "qualidade", "hashBruto"];
    private static readonly HashSet<string> Granularidades = ["Diaria", "Pentada", "Decada"];
    private static readonly HashSet<string> Qualidades = ["Actualizado", "Preliminar", "Atrasado", "EmFalta"];
    private static readonly HashSet<string> TiposLocal = ["Estacao", "Celula"];
    private static readonly HashSet<string> Origens = ["real", "simulada", "manual"];

    public static bool Valido(JsonNode? documento)
    {
        if (documento is not JsonObject d) return false;
        foreach (var (k, _) in d) if (!Propriedades.Contains(k)) return false;
        foreach (var k in Obrigatorias) if (!d.ContainsKey(k)) return false;

        if (!Texto(d["fonte"], 1, 40) || !Texto(d["versaoConjunto"], 1, 40)) return false;
        if (!Data(d["inicio"]) || !Data(d["fim"])) return false;
        if (!Enum(d["granularidade"], Granularidades) || !Enum(d["qualidade"], Qualidades, out var qualidade)) return false;
        if (!Hash(d["hashBruto"])) return false;

        // milimetros: número ≥ 0 ou null; null ⇔ qualidade EmFalta (if/then/else do esquema).
        var mm = d["milimetros"];
        if (mm is null) { if (qualidade != "EmFalta") return false; }
        else if (!Numero(mm, out var v) || v < 0 || qualidade == "EmFalta") return false;

        foreach (var (k, max) in new[] { ("valorBruto", 40), ("unidadeOriginal", 30), ("codigoFalta", 20), ("linhaOrigem", 60) })
            if (d.TryGetPropertyValue(k, out var n) && n is not null && !Texto(n, 0, max)) return false;
        if (d.TryGetPropertyValue("origemDados", out var o) && o is not null && !Enum(o, Origens)) return false;

        if (d["local"] is not JsonObject l) return false;
        foreach (var (k, _) in l) if (!PropriedadesLocal.Contains(k)) return false;
        foreach (var k in PropriedadesLocal) if (!l.ContainsKey(k)) return false;
        if (!Enum(l["tipo"], TiposLocal) || !Texto(l["codigo"], 1, 80)) return false;
        if (!Numero(l["latitude"], out var lat) || lat is < -90 or > 90) return false;
        if (!Numero(l["longitude"], out var lon) || lon is < -180 or > 180) return false;
        if (l["altitude"] is { } alt && !Numero(alt, out _)) return false;
        return true;
    }

    /// <summary>Texto ASCII com o comprimento dentro dos limites (fora de ASCII: na dúvida, deixa para o esquema).</summary>
    private static bool Texto(JsonNode? n, int min, int max)
    {
        if (n is not JsonValue v || !v.TryGetValue<string>(out var s)) return false;
        foreach (var c in s) if (c > 127) return false;
        return s.Length >= min && s.Length <= max;
    }

    private static bool Enum(JsonNode? n, HashSet<string> valores) => Enum(n, valores, out _);

    private static bool Enum(JsonNode? n, HashSet<string> valores, out string? valor)
    {
        valor = null;
        if (n is not JsonValue v || !v.TryGetValue<string>(out var s) || !valores.Contains(s)) return false;
        valor = s;
        return true;
    }

    /// <summary>^[0-9]{4}-[0-9]{2}-[0-9]{2}T[0-9]{2}:[0-9]{2}:[0-9]{2}Z$</summary>
    private static bool Data(JsonNode? n)
    {
        if (n is not JsonValue v || !v.TryGetValue<string>(out var s) || s.Length != 20) return false;
        for (var i = 0; i < 20; i++)
        {
            var esperado = i switch { 4 or 7 => '-', 10 => 'T', 13 or 16 => ':', 19 => 'Z', _ => '#' };
            if (esperado == '#' ? s[i] is < '0' or > '9' : s[i] != esperado) return false;
        }
        return true;
    }

    /// <summary>^[0-9a-f]{64}$</summary>
    private static bool Hash(JsonNode? n)
    {
        if (n is not JsonValue v || !v.TryGetValue<string>(out var s) || s.Length != 64) return false;
        foreach (var c in s) if (c is not ((>= '0' and <= '9') or (>= 'a' and <= 'f'))) return false;
        return true;
    }

    /// <summary>Número finito, guardado como double, decimal (sem perda), int ou long; outro tipo: na dúvida, false.</summary>
    private static bool Numero(JsonNode? n, out double valor)
    {
        valor = 0;
        if (n is not JsonValue v) return false;
        if (v.TryGetValue<double>(out var d)) valor = d;
        else if (v.TryGetValue<decimal>(out var m)) { valor = (double)m; if ((decimal)valor != m) return false; } // conversão com perda: na dúvida
        else if (v.TryGetValue<int>(out var i)) valor = i;
        else if (v.TryGetValue<long>(out var l)) valor = l;
        else return false; // JsonElement e outros: deixa para o esquema
        return double.IsFinite(valor);
    }
}
