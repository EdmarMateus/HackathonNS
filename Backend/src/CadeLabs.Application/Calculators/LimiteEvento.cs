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

    public static Resultado Calcular(EventoSinistro e) => Calcular(Entradas(e), e.NormalMm, e.Nivel);

    public static Resultado Calcular(EntradasSinistro? entradas, decimal normalMm, int? nivel)
    {
        if (entradas?.Excesso is { } ex)
            return new(Arredondamento.Mm(normalMm * ex.GatilhoPctNormal / 100m), "acima",
                $"Excesso de chuva: paga a partir de {ex.GatilhoPctNormal:0.#} % da normal e o capital todo a {ex.SaidaPctNormal:0.#} %.",
                ex.GatilhoPctNormal);
        var niveis = entradas?.Niveis ?? [];
        NivelSeveridade? n = nivel is { } nv ? niveis.FirstOrDefault(x => x.Nivel == nv) : null;
        n ??= niveis.OrderBy(x => x.Nivel).FirstOrDefault();
        if (n is null)
            return new(normalMm, "abaixo", "Seca: sem níveis guardados nas entradas; limite igual à normal.", null);
        return new(Arredondamento.Mm(normalMm * n.LimitePctNormal / 100m), "abaixo",
            $"Seca, nível {n.Nivel}: chuva até {n.LimitePctNormal:0.#} % da normal paga {n.CapitalPct:0.#} % do capital.", n.LimitePctNormal);
    }
}
