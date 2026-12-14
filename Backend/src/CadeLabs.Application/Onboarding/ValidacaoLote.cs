using System.Globalization;
using CadeLabs.Application.Calculators;
using CadeLabs.Application.Configuracao;
using CadeLabs.Application.Extensions;
using CadeLabs.Domain.Catalogos;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Regras;

namespace CadeLabs.Application.Onboarding;

/// <summary>Completude de um local no período do lote (todos os dias entre a primeira e a última data do lote).</summary>
public record CompletudeLocal(string Local, DateOnly De, DateOnly Ate, int DiasEsperados, int ComValor, int EmFalta, int Ausentes, decimal Percentagem);

/// <summary>
/// Verificações de um lote já mapeado (função pura): completude, valores impossíveis, saltos, locais e unidade.
/// Erros impedem a aceitação; avisos têm de ser vistos mas não impedem. Nunca altera um valor.
/// </summary>
public static class ValidacaoLote
{
    public static IReadOnlyList<CompletudeLocal> Verificar(ResultadoMapeamento r, IReadOnlyDictionary<string, LocalObservacao> existentes,
        OpcoesOnboarding o, OpcoesObservacoes obs)
    {
        var oc = r.Ocorrencias;
        foreach (var x in r.Observacoes)
        {
            if (x.Milimetros is not { } mm) continue;
            var dias = PeriodoObservacao.Dias(x.Inicio, x.Fim);
            if (mm < 0)
                oc.Erro("VALOR_NEGATIVO", "Chuva negativa (não é código de falta do mapeamento).", $"{x.Origem}: {x.EstacaoFonte} {x.Inicio:yyyy-MM-dd} = {Num(mm)} mm");
            else if (mm > obs.LimiteMmPorDia * dias)
                oc.Erro("ACIMA_DO_TETO", $"Acima do teto físico ({obs.LimiteMmPorDia.ToMm()} por dia): provável unidade ou vírgula trocada.",
                    $"{x.Origem}: {x.EstacaoFonte} {x.Inicio:yyyy-MM-dd} = {Num(mm)} mm");
        }

        foreach (var porLocal in r.Observacoes.GroupBy(x => x.Local.Codigo))
        {
            var humidos = porLocal.Where(x => x.Milimetros > 0).Select(x => x.Milimetros!.Value).ToList();
            if (humidos.Count >= 5)
            {
                var media = humidos.Average();
                foreach (var x in porLocal.Where(x => x.Milimetros >= o.SaltoMinimoMm && x.Milimetros >= o.SaltoFactorMediaDiasHumidos * media))
                    oc.Aviso("SALTO_IMPROVAVEL",
                        $"Valor de pelo menos {o.SaltoMinimoMm.ToMm()} e {o.SaltoFactorMediaDiasHumidos}× a média dos dias com chuva do local: confirmar com a fonte (não se corrige).",
                        $"{x.Origem}: {porLocal.Key} {x.Inicio:yyyy-MM-dd} = {Num(x.Milimetros!.Value)} mm (média dos dias com chuva {Num(Arredondamento.Mm(media))} mm)");
            }

            var anos = porLocal.Where(x => x.Milimetros is not null).GroupBy(x => x.Inicio.Year)
                .Where(g => g.Count() >= o.DiasMinimosAnoParaUnidade).Select(g => (Ano: g.Key, Total: g.Sum(x => x.Milimetros!.Value))).ToList();
            if (anos.Count > 0 && anos.Max(a => a.Total) < o.UnidadeSuspeitaTotalAnualMm)
                oc.Aviso("UNIDADE_SUSPEITA", $"O maior total anual do local fica abaixo de {o.UnidadeSuspeitaTotalAnualMm.ToMm()}: a unidade pode estar errada (polegadas? cm?).",
                    $"{porLocal.Key}: máximo anual {Num(anos.Max(a => a.Total))} mm ({anos.MaxBy(a => a.Total).Ano})");
            var naoZero = porLocal.Where(x => x.Milimetros > 0).Select(x => x.Milimetros!.Value).ToList();
            if (naoZero.Count >= 10 && naoZero.All(v => Math.Abs(v / 2.54m - Math.Round(v / 2.54m)) < 0.01m))
                oc.Aviso("UNIDADE_SUSPEITA", "Todos os valores são múltiplos de 2,54 mm (resolução de 0,1 polegada): dados de origem em polegadas?",
                    $"{porLocal.Key}: {naoZero.Count} valores, ex.: {string.Join(", ", naoZero.Take(3).Select(Num))} mm");
        }

        var mapeados = r.Locais.Values.DistinctBy(l => l.Codigo, StringComparer.OrdinalIgnoreCase).ToList();
        foreach (var l in mapeados)
        {
            if (!CatalogoProvincias.DentroDeAngola(l.Latitude, l.Longitude))
            {
                oc.Erro("LOCAL_FORA_DE_ANGOLA", "Coordenadas fora de Angola (ou latitude e longitude trocadas).", $"{l.Codigo}: ({Num(l.Latitude)}, {Num(l.Longitude)})");
                continue;
            }
            var maisProxima = CatalogoProvincias.Todas.MinBy(p => DistanciaCalculator.Km(l.Latitude, l.Longitude, p.Latitude, p.Longitude))!;
            if (l.Provincia is { } prov && prov != maisProxima.Provincia)
                oc.Aviso("LOCAL_FORA_DA_PROVINCIA",
                    "A província indicada não é a da capital mais próxima. Método aproximado (sem limites oficiais das províncias): confirmar.",
                    $"{l.Codigo}: indicada {prov.GetDescription()}, capital mais próxima {maisProxima.Nome} ({maisProxima.Provincia.GetDescription()})");
            if (!existentes.ContainsKey(l.Codigo))
                oc.Aviso("ESTACAO_NOVA_POR_VALIDAR", "Local novo: fica Por validar até alguém confirmar onde está.", $"{l.Codigo} em ({Num(l.Latitude)}, {Num(l.Longitude)})");
        }
        var todos = mapeados.Select(l => (l.Codigo, l.Latitude, l.Longitude))
            .Concat(existentes.Values.Where(e => !mapeados.Any(m => m.Codigo.Equals(e.Codigo, StringComparison.OrdinalIgnoreCase)))
                .Select(e => (e.Codigo, e.Latitude, e.Longitude))).ToList();
        foreach (var l in mapeados)
        foreach (var outro in todos.Where(t => !t.Codigo.Equals(l.Codigo, StringComparison.OrdinalIgnoreCase)
                     && Math.Abs(t.Latitude - l.Latitude) <= o.ToleranciaMesmoPontoGraus && Math.Abs(t.Longitude - l.Longitude) <= o.ToleranciaMesmoPontoGraus))
            if (string.CompareOrdinal(l.Codigo, outro.Codigo) < 0 || !mapeados.Any(m => m.Codigo == outro.Codigo))
                oc.Aviso("LOCAIS_NO_MESMO_PONTO", "Dois códigos no mesmo ponto: provável a mesma estação com nomes diferentes.",
                    $"{l.Codigo} e {outro.Codigo} em ({Num(l.Latitude)}, {Num(l.Longitude)})");

        var completude = new List<CompletudeLocal>();
        if (r.Observacoes.Count == 0) return completude;
        var de = r.Observacoes.Min(x => x.Inicio);
        var ate = r.Observacoes.Max(x => x.Fim);
        var esperados = PeriodoObservacao.Dias(de, ate);
        foreach (var porLocal in r.Observacoes.GroupBy(x => x.Local.Codigo).OrderBy(g => g.Key))
        {
            var comValor = porLocal.Where(x => x.Milimetros is not null).Sum(x => PeriodoObservacao.Dias(x.Inicio, x.Fim));
            var emFalta = porLocal.Where(x => x.Milimetros is null).Sum(x => PeriodoObservacao.Dias(x.Inicio, x.Fim));
            var ausentes = Math.Max(0, esperados - comValor - emFalta);
            completude.Add(new CompletudeLocal(porLocal.Key, de, ate, esperados, comValor, emFalta, ausentes,
                Math.Round(100m * comValor / esperados, 2, MidpointRounding.AwayFromZero)));
            if (ausentes > 0)
                oc.Aviso("LACUNAS", "Dias sem nenhuma linha no ficheiro (contam como em falta, nunca como zero).",
                    $"{porLocal.Key}: {ausentes} de {esperados} dias sem linha");
        }
        return completude;
    }

    private static string Num(decimal v) => v.ToString(CultureInfo.InvariantCulture);
    private static string Num(double v) => v.ToString(CultureInfo.InvariantCulture);
}
