using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Regras;

namespace CadeLabs.Application.Calculators;

/// <param name="Milimetros">Nulo = em falta (algum dia em falta ou sem valor), nunca zero.</param>
/// <param name="Calibrado">O valor usa milímetros calibrados (homologados) em vez dos originais.</param>
public record ValorPentada(DateOnly Inicio, DateOnly Fim, decimal? Milimetros, bool Calibrado);

/// <summary>
/// Leva observações de uma fonte num local para pêntadas. Funções puras.
/// Por período escolhe-se a versão Final, se existir, e depois a ingerida mais recentemente.
/// Pêntada publicada: usa-se tal como está. Dias: somam-se se existirem todos os dias da pêntada e todos tiverem valor;
/// senão a pêntada fica em falta. Décadas não se partem em pêntadas e ficam de fora.
/// </summary>
public static class AgregacaoPentadas
{
    /// <summary>Pêntadas inteiramente dentro de [inicio, fim].</summary>
    public static IReadOnlyList<(DateOnly Inicio, DateOnly Fim)> Pentadas(DateOnly inicio, DateOnly fim)
    {
        var lista = new List<(DateOnly, DateOnly)>();
        var p = PeriodoObservacao.Pentada(inicio);
        if (p.Inicio < inicio) p = PeriodoObservacao.Pentada(p.Fim.AddDays(1));
        while (p.Fim <= fim)
        {
            lista.Add(p);
            p = PeriodoObservacao.Pentada(p.Fim.AddDays(1));
        }
        return lista;
    }

    /// <summary>Uma observação por período (Final antes de Preliminar; depois a mais recente).</summary>
    public static IReadOnlyList<ObservacaoPrecipitacao> MelhorPorPeriodo(
        IEnumerable<ObservacaoPrecipitacao> observacoes, IReadOnlyDictionary<Guid, EstadoVersao> estadoPorVersao) =>
        observacoes
            .GroupBy(o => (o.Inicio, o.Fim))
            .Select(g => g
                .OrderByDescending(o => estadoPorVersao.TryGetValue(o.VersaoId, out var e) && e == EstadoVersao.Final)
                .ThenByDescending(o => o.IngeridaEm)
                .First())
            .ToList();

    /// <summary>Valores por pêntada de UMA fonte num local. <paramref name="usarCalibrados"/>: calibrado se existir, senão o original.</summary>
    public static IReadOnlyDictionary<DateOnly, ValorPentada> Agregar(
        IEnumerable<ObservacaoPrecipitacao> observacoes, IReadOnlyDictionary<Guid, EstadoVersao> estadoPorVersao,
        IReadOnlyList<(DateOnly Inicio, DateOnly Fim)> pentadas, bool usarCalibrados)
    {
        var melhores = MelhorPorPeriodo(observacoes, estadoPorVersao);
        var porPentada = melhores.Where(o => o.Granularidade == Granularidade.Pentada).ToDictionary(o => o.Inicio);
        var porDia = melhores.Where(o => o.Granularidade == Granularidade.Diaria).ToDictionary(o => o.Inicio);

        (decimal? Mm, bool Calibrado) Valor(ObservacaoPrecipitacao o) =>
            usarCalibrados && o.MilimetrosCalibrados is { } c ? (c, true) : (o.Milimetros, false);

        var resultado = new Dictionary<DateOnly, ValorPentada>();
        foreach (var (inicio, fim) in pentadas)
        {
            if (porPentada.TryGetValue(inicio, out var p))
            {
                var (mm, cal) = Valor(p);
                resultado[inicio] = new ValorPentada(inicio, fim, mm, cal);
                continue;
            }
            var dias = Enumerable.Range(0, fim.DayNumber - inicio.DayNumber + 1).Select(i => inicio.AddDays(i)).ToList();
            var obs = dias.Select(d => porDia.GetValueOrDefault(d)).ToList();
            if (obs.All(o => o is null)) continue; // a fonte não tem nada nesta pêntada
            var valores = obs.Select(o => o is null ? ((decimal?)null, false) : Valor(o)).ToList();
            var completo = valores.All(v => v.Item1 is not null);
            resultado[inicio] = new ValorPentada(inicio, fim, completo ? valores.Sum(v => v.Item1!.Value) : null, valores.Any(v => v.Item2));
        }
        return resultado;
    }
}
