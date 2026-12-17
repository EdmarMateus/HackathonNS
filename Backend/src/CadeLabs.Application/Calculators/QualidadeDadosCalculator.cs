using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.Calculators;

/// <summary>Uma observação diária para as regras de qualidade.</summary>
public record ObservacaoQualidade(Guid Id, DateOnly Data, decimal? Milimetros);

/// <summary>Limiares das regras (parâmetros QUALIDADE_*) e meses da época das chuvas da região.</summary>
public record RegrasQualidade(decimal MaxDiarioMm, int ZerosSeguidosMax, int RepetidosMax, IReadOnlySet<int> MesesChuvosos, DateOnly Hoje);

/// <summary>Resultado de uma observação. Motivo nulo = Válida.</summary>
public record AvaliacaoQualidade(Guid Id, EstadoQualidadeObservacao Estado, string? Motivo);

/// <summary>Limiares da saúde dos dados (completude e frescura).</summary>
public record LimiaresSaude(decimal CompletudeDegradadaPct, decimal CompletudeCriticaPct, int FrescuraDegradadaDias, int FrescuraCriticaDias);

/// <param name="CompletudePct">Dias com valor válido ÷ dias da janela, em %.</param>
/// <param name="DiasSemDados">Dias desde o último valor (nulo sem dados).</param>
public record SaudeCalculada(SaudeDados Estado, decimal CompletudePct, int? DiasSemDados, IReadOnlyList<string> Motivos);

/// <summary>
/// Regras de qualidade dos dados (fecho dos dados, D3). Funções puras: os valores nunca mudam, só o estado.
/// Rejeitada: data futura ou valor negativo. Suspeita: acima do máximo diário plausível, zeros seguidos na época das chuvas
/// (os zeros na época seca são legítimos), o mesmo valor repetido muitos dias. Valores em falta não mudam de estado (são lacunas).
/// </summary>
public static class QualidadeDadosCalculator
{
    public const string DataFutura = "DATA_FUTURA";
    public const string ValorNegativo = "VALOR_NEGATIVO";
    public const string AcimaDoMaximo = "ACIMA_DO_MAXIMO_DIARIO";
    public const string ZerosSeguidos = "ZEROS_SEGUIDOS_EPOCA_CHUVOSA";
    public const string ValorRepetido = "VALOR_REPETIDO";

    /// <summary>Avalia a série de um par fonte × local, ordenada ou não por data.</summary>
    public static IReadOnlyList<AvaliacaoQualidade> Avaliar(IEnumerable<ObservacaoQualidade> serie, RegrasQualidade r)
    {
        var obs = serie.OrderBy(o => o.Data).ToList();
        var estado = obs.ToDictionary(o => o.Id, _ => (EstadoQualidadeObservacao.Valida, (string?)null));
        void Marcar(Guid id, EstadoQualidadeObservacao e, string motivo)
        {
            var (actual, _) = estado[id];
            if (actual == EstadoQualidadeObservacao.Rejeitada) return; // rejeitada fica rejeitada
            if (actual == EstadoQualidadeObservacao.Suspeita && e == EstadoQualidadeObservacao.Suspeita) return; // fica o primeiro motivo
            estado[id] = (e, motivo);
        }

        foreach (var o in obs)
        {
            if (o.Data > r.Hoje) Marcar(o.Id, EstadoQualidadeObservacao.Rejeitada, $"{DataFutura}: data {o.Data:yyyy-MM-dd} posterior a hoje.");
            else if (o.Milimetros < 0) Marcar(o.Id, EstadoQualidadeObservacao.Rejeitada, $"{ValorNegativo}: {o.Milimetros} mm.");
            else if (o.Milimetros > r.MaxDiarioMm)
                Marcar(o.Id, EstadoQualidadeObservacao.Suspeita, $"{AcimaDoMaximo}: {o.Milimetros} mm acima de {r.MaxDiarioMm} mm.");
        }

        // Sequências: dias seguidos (sem buracos de data) com 0 na época das chuvas, ou com o mesmo valor diferente de 0.
        foreach (var seq in Sequencias(obs, o => o.Milimetros == 0m && r.MesesChuvosos.Contains(o.Data.Month), (a, b) => true))
            if (seq.Count >= r.ZerosSeguidosMax)
                foreach (var o in seq)
                    Marcar(o.Id, EstadoQualidadeObservacao.Suspeita,
                        $"{ZerosSeguidos}: {seq.Count} dias seguidos com 0 na época das chuvas ({seq[0].Data:yyyy-MM-dd} a {seq[^1].Data:yyyy-MM-dd}).");
        foreach (var seq in Sequencias(obs, o => o.Milimetros is > 0m, (a, b) => a.Milimetros == b.Milimetros))
            if (seq.Count >= r.RepetidosMax)
                foreach (var o in seq)
                    Marcar(o.Id, EstadoQualidadeObservacao.Suspeita,
                        $"{ValorRepetido}: {seq[0].Milimetros} mm repetido {seq.Count} dias seguidos ({seq[0].Data:yyyy-MM-dd} a {seq[^1].Data:yyyy-MM-dd}).");

        return obs.Select(o => new AvaliacaoQualidade(o.Id, estado[o.Id].Item1, estado[o.Id].Item2)).ToList();
    }

    private static List<List<ObservacaoQualidade>> Sequencias(List<ObservacaoQualidade> obs, Func<ObservacaoQualidade, bool> entra,
        Func<ObservacaoQualidade, ObservacaoQualidade, bool> continua)
    {
        var r = new List<List<ObservacaoQualidade>>();
        List<ObservacaoQualidade>? actual = null;
        foreach (var o in obs)
        {
            if (!entra(o)) { actual = null; continue; }
            if (actual is not null && o.Data == actual[^1].Data.AddDays(1) && continua(actual[^1], o)) actual.Add(o);
            else { actual = [o]; r.Add(actual); }
        }
        return r;
    }

    /// <summary>Saúde de uma série numa janela de <paramref name="diasJanela"/> dias até hoje.</summary>
    public static SaudeCalculada Saude(int diasComValor, int diasJanela, DateOnly? ultimaData, DateOnly hoje, LimiaresSaude l)
    {
        if (ultimaData is null) return new SaudeCalculada(SaudeDados.SemDados, 0m, null, ["Sem nenhum valor recebido."]);
        var completude = diasJanela <= 0 ? 0m : Math.Round(100m * Math.Min(diasComValor, diasJanela) / diasJanela, 1, MidpointRounding.AwayFromZero);
        var atraso = Math.Max(0, hoje.DayNumber - ultimaData.Value.DayNumber);
        var motivos = new List<string>();
        var estado = SaudeDados.Saudavel;
        if (completude < l.CompletudeCriticaPct || atraso > l.FrescuraCriticaDias)
        {
            estado = SaudeDados.Critica;
            if (completude < l.CompletudeCriticaPct) motivos.Add($"Completude {completude} % abaixo de {l.CompletudeCriticaPct} % (crítica).");
            if (atraso > l.FrescuraCriticaDias) motivos.Add($"{atraso} dias sem dados novos (crítico acima de {l.FrescuraCriticaDias}).");
        }
        else if (completude < l.CompletudeDegradadaPct || atraso > l.FrescuraDegradadaDias)
        {
            estado = SaudeDados.Degradada;
            if (completude < l.CompletudeDegradadaPct) motivos.Add($"Completude {completude} % abaixo de {l.CompletudeDegradadaPct} %.");
            if (atraso > l.FrescuraDegradadaDias) motivos.Add($"{atraso} dias sem dados novos (degradada acima de {l.FrescuraDegradadaDias}).");
        }
        return new SaudeCalculada(estado, completude, atraso, motivos);
    }

    /// <summary>Intervalo de confiança de Wilson (95 %) para uma proporção k/n, em %.</summary>
    public static (decimal Min, decimal Max) Wilson(int k, int n, double z = 1.96)
    {
        if (n <= 0) return (0m, 100m);
        var p = (double)k / n;
        var den = 1 + z * z / n;
        var centro = (p + z * z / (2 * n)) / den;
        var meia = z * Math.Sqrt(p * (1 - p) / n + z * z / (4.0 * n * n)) / den;
        return ((decimal)Math.Round(Math.Max(0, centro - meia) * 100, 1), (decimal)Math.Round(Math.Min(1, centro + meia) * 100, 1));
    }
}
