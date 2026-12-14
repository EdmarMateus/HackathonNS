using CadeLabs.Application.Extensions;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.Calculators;

/// <param name="Diferenca">Esta fonte − valor de decisão, em mm (nulo se faltar um dos dois).</param>
public record ValorFonteConsenso(Guid FonteDadosId, string FonteCodigo, PapelFonte Papel, decimal? Milimetros, bool Calibrado, decimal? Diferenca);

/// <param name="Milimetros">Valor usado nas decisões. Nulo = nenhuma fonte de decisão tem valor (nunca zero).</param>
/// <param name="Decisora">Fonte que deu o valor (Principal ou, se faltar, Contingência).</param>
/// <param name="Outras">Confirmações e sombras, só para comparação: não alteram <see cref="Milimetros"/>.</param>
public record ResultadoConsenso(DateOnly Inicio, DateOnly Fim, decimal? Milimetros, ValorFonteConsenso? Decisora,
    IReadOnlyList<ValorFonteConsenso> Outras, string Explicacao);

/// <summary>
/// Valor de chuva usado nas decisões, por pêntada, a partir dos papéis das fontes numa província. Função pura.
/// Ordem: atribuições Principal elegíveis (por prioridade) e depois Contingência elegíveis (por prioridade); a primeira com
/// valor decide. Confirmação e Sombra mostram-se com a diferença, mas nunca entram na decisão.
/// Trocar quem decide é mudar o papel da atribuição (dados), nunca código.
/// </summary>
public static class ConsensoCalculator
{
    public static IReadOnlyList<ResultadoConsenso> Calcular(
        IReadOnlyList<AtribuicaoFonte> atribuicoesDaProvincia,
        IReadOnlyDictionary<Guid, FonteDados> fontes,
        IReadOnlyList<(DateOnly Inicio, DateOnly Fim)> pentadas,
        IReadOnlyDictionary<Guid, IReadOnlyDictionary<DateOnly, ValorPentada>> valoresPorFonte)
    {
        var decisao = ResolucaoFontes.PapeisDeDecisao
            .SelectMany(papel => atribuicoesDaProvincia
                .Where(a => a.Papel == papel && fontes.TryGetValue(a.FonteDadosId, out var f) && ResolucaoFontes.Elegivel(f, papel))
                .OrderBy(a => a.Prioridade))
            .ToList();
        var informativas = atribuicoesDaProvincia
            .Where(a => a.Papel is PapelFonte.Confirmacao or PapelFonte.Sombra && fontes.ContainsKey(a.FonteDadosId))
            .Where(a => a.Papel == PapelFonte.Sombra || ResolucaoFontes.Elegivel(fontes[a.FonteDadosId], a.Papel))
            .OrderBy(a => a.Papel).ThenBy(a => a.Prioridade)
            .ToList();

        ValorPentada? Valor(Guid fonteId, DateOnly inicio) => valoresPorFonte.GetValueOrDefault(fonteId)?.GetValueOrDefault(inicio);

        var resultado = new List<ResultadoConsenso>();
        foreach (var (inicio, fim) in pentadas)
        {
            ValorFonteConsenso? decisora = null;
            foreach (var a in decisao)
            {
                var v = Valor(a.FonteDadosId, inicio);
                if (v?.Milimetros is null) continue;
                decisora = new ValorFonteConsenso(a.FonteDadosId, fontes[a.FonteDadosId].Codigo, a.Papel, v.Milimetros, v.Calibrado, 0m);
                break;
            }
            var mm = decisora?.Milimetros;
            var outras = informativas.Select(a =>
            {
                var v = Valor(a.FonteDadosId, inicio);
                return new ValorFonteConsenso(a.FonteDadosId, fontes[a.FonteDadosId].Codigo, a.Papel, v?.Milimetros, v?.Calibrado ?? false,
                    v?.Milimetros is { } x && mm is { } y ? x - y : null);
            }).ToList();

            var explicacao = decisora is null
                ? $"Pêntada de {inicio.ToData()} a {fim.ToData()}: nenhuma fonte principal ou de contingência tem valor. Em falta, não é zero."
                : $"Pêntada de {inicio.ToData()} a {fim.ToData()}: chuva acumulada {decisora.Milimetros!.Value.ToMm()}, da fonte " +
                  $"{decisora.FonteCodigo} ({decisora.Papel.GetDescription().ToLowerInvariant()}{(decisora.Calibrado ? ", valor calibrado" : "")}). " +
                  (outras.Count == 0 ? "" : "Confirmação e sombra só se comparam: " +
                      string.Join("; ", outras.Select(o => $"{o.FonteCodigo} ({o.Papel.GetDescription().ToLowerInvariant()}) " +
                          (o.Milimetros is { } m ? $"{m.ToMm()}, diferença {o.Diferenca!.Value.ToMm()}" : "em falta"))) + ".");
            resultado.Add(new ResultadoConsenso(inicio, fim, mm, decisora, outras, explicacao));
        }
        return resultado;
    }
}
