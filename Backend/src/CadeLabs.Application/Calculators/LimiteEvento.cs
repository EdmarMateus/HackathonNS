using System.Text.Json;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Regras;

namespace CadeLabs.Application.Calculators;

/// <summary>Limite (mm) e regra aplicada de um evento, lidos das entradas guardadas (A7, A8, A10). Função pura.</summary>
public static class LimiteEvento
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public record Resultado(decimal LimiteMm, string Direccao, string Regra, decimal? PctNormalLimite);

    public static EntradasSinistro? Entradas(EventoSinistro e)
    {
        try { return JsonSerializer.Deserialize<EntradasSinistro>(e.EntradasJson, Json); }
        catch (JsonException) { return null; }
    }

    /// <summary>O nível atingido; sem nível, o primeiro limite do lado da chuva (pouca: seca ligeira; muita: excesso ligeiro).</summary>
    public static Resultado Calcular(EventoSinistro e) => Calcular(Entradas(e)?.Niveis, e.ChuvaMm, e.NormalMm);

    public static Resultado Calcular(IReadOnlyList<NivelIndice>? niveis, decimal chuvaMm, decimal normalMm)
    {
        if (niveis is not { Count: > 0 } || niveis.Any(n => !Enum.IsDefined(n.Tipo)) || normalMm <= 0)
            return new(normalMm, "abaixo", "Regras anteriores ao Anexo A: limite igual à normal.", null);
        var tabela = new TabelaIndice(niveis);
        var indice = TabelaIndice.Indice(chuvaMm, normalMm);
        var n = tabela.Avaliar(indice) ?? (indice <= 100m ? tabela.Seca.First() : tabela.Excesso.First());
        var seca = n.Tipo == TipoEventoIndice.Seca;
        return new(Arredondamento.Mm(n.LimiteMm(normalMm)), seca ? "abaixo" : "acima",
            $"{n.Nome}: {(seca ? "menos" : "mais")} de {n.LimitePct:0.#} % da normal paga {n.IndemnizacaoPct:0.#} % do capital.", n.LimitePct);
    }
}
