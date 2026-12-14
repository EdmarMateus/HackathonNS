using CadeLabs.Application.Calculators;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Regras;

namespace CadeLabs.Application.Volume;

/// <summary>
/// Pêntadas pré-calculadas de uma fonte num local (função pura). Por período usa a melhor versão (Final, depois a mais recente).
/// Pêntada publicada pela fonte: usa-se como está. Dias: soma só os que têm valor; Milimetros nulo se nenhum tiver.
/// Pêntadas sem nenhuma observação não geram linha.
/// </summary>
public static class AcumuladoPentadaCalculator
{
    public const string Metodo =
        "Soma dos dias com valor por pêntada (1–5, 6–10, 11–15, 16–20, 21–25, 26–fim); completude = dias com valor ÷ dias da pêntada. " +
        "Pêntada publicada pela fonte usada tal como está. Por dia, versão Final antes da mais recente. Falta nunca vira zero.";

    public static int PentadaDoAno(DateOnly inicio) => (inicio.Month - 1) * 6 + Math.Min((inicio.Day - 1) / 5, 5) + 1;

    public static IReadOnlyList<AcumuladoPentada> Calcular(Guid localId, Guid fonteId, IEnumerable<ObservacaoPrecipitacao> observacoes,
        IReadOnlyDictionary<Guid, EstadoVersao> estadoPorVersao, DateTime agora)
    {
        var melhores = AgregacaoPentadas.MelhorPorPeriodo(observacoes, estadoPorVersao);
        var publicadas = melhores.Where(o => o.Granularidade == Granularidade.Pentada).ToDictionary(o => o.Inicio);
        var porPentada = melhores.Where(o => o.Granularidade == Granularidade.Diaria)
            .GroupBy(o => PeriodoObservacao.Pentada(o.Inicio)).ToDictionary(g => g.Key, g => g.ToList());
        var chaves = porPentada.Keys.Concat(publicadas.Values.Select(p => (p.Inicio, p.Fim))).Distinct().OrderBy(p => p.Inicio);

        var r = new List<AcumuladoPentada>();
        foreach (var (inicio, fim) in chaves)
        {
            var esperados = fim.DayNumber - inicio.DayNumber + 1;
            int comDado;
            decimal? mm;
            var publicada = publicadas.TryGetValue(inicio, out var p);
            if (publicada)
            {
                mm = p!.Milimetros;
                comDado = mm is null ? 0 : esperados;
            }
            else
            {
                var comValor = porPentada[(inicio, fim)].Where(o => o.Milimetros is not null).ToList();
                comDado = comValor.Count;
                mm = comDado == 0 ? null : comValor.Sum(o => o.Milimetros!.Value);
            }
            r.Add(new AcumuladoPentada
            {
                LocalObservacaoId = localId,
                FonteDadosId = fonteId,
                Inicio = inicio,
                Fim = fim,
                PentadaDoAno = PentadaDoAno(inicio),
                Milimetros = mm is { } v ? Arredondamento.MmGuardado(v) : null,
                DiasComDado = comDado,
                DiasEsperados = esperados,
                CompletudePct = Math.Round(100m * comDado / esperados, 2, MidpointRounding.AwayFromZero),
                Publicada = publicada,
                CalculadoEm = agora
            });
        }
        return r;
    }
}
