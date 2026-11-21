namespace CadeLabs.Domain.Rules;

/// Seca: paga quando P <= limite. Excesso: paga quando P >= limite.
public enum SentidoLimiar { AteLimite = 1, DesdeLimite = 2 }
public enum EstadoAvaliacao { SemActivacao, Aprovado, RequerAnalise, Bloqueado }

public sealed record NivelPagamento(string Nome, decimal LimiteMm, decimal Fraccao);
public sealed record RegrasCobertura(SentidoLimiar Sentido, IReadOnlyList<NivelPagamento> Niveis, string Versao);

public sealed record DiaObservado(DateOnly Data, decimal? ValorMm);   // null = em falta, nunca equivale a zero
public sealed record ResultadoJanela(bool Valida, decimal AcumuladoMm, int DiasEsperados, int DiasValidos, IReadOnlyList<string> Problemas);

public sealed record ResultadoAvaliacao(
    EstadoAvaliacao Estado, decimal AcumuladoMm, NivelPagamento? Nivel, decimal Indemnizacao, string Motivo);

public static class CalculadoraAcumulado
{
    public static ResultadoJanela Calcular(DateOnly inicio, DateOnly fim, IEnumerable<DiaObservado> dias)
    {
        var problemas = new List<string>();
        var esperados = fim.DayNumber - inicio.DayNumber + 1;
        var validos = new Dictionary<DateOnly, decimal>();
        var quarentena = new HashSet<DateOnly>();

        foreach (var d in dias.Where(d => d.Data >= inicio && d.Data <= fim))
        {
            if (d.ValorMm is null) continue;
            if (d.ValorMm < 0)
            {
                quarentena.Add(d.Data);
                problemas.Add($"{d.Data:yyyy-MM-dd}: valor negativo");
                continue;
            }
            if (validos.TryGetValue(d.Data, out var existente) && existente != d.ValorMm)
            {
                quarentena.Add(d.Data);
                problemas.Add($"{d.Data:yyyy-MM-dd}: duplicado divergente");
                continue;
            }
            validos[d.Data] = d.ValorMm.Value;
        }
        foreach (var q in quarentena) validos.Remove(q);

        var faltam = esperados - validos.Count;
        if (faltam > 0) problemas.Add($"{faltam} dia(s) sem valor válido");
        return new(faltam == 0, validos.Values.Sum(), esperados, validos.Count, problemas);
    }
}

public static class MotorDeActivacao
{
    public static NivelPagamento? NivelPara(RegrasCobertura regras, decimal acumuladoMm) =>
        regras.Sentido == SentidoLimiar.AteLimite
            ? regras.Niveis.Where(n => acumuladoMm <= n.LimiteMm).OrderBy(n => n.LimiteMm).FirstOrDefault()
            : regras.Niveis.Where(n => acumuladoMm >= n.LimiteMm).OrderByDescending(n => n.LimiteMm).FirstOrDefault();

    public static ResultadoAvaliacao Avaliar(
        RegrasCobertura regras, decimal capitalAoa, ResultadoJanela janela,
        decimal? confirmacaoMm = null, decimal toleranciaFontes = 0.20m)
    {
        if (!janela.Valida)
            return new(EstadoAvaliacao.Bloqueado, janela.AcumuladoMm, null, 0,
                "Dados insuficientes: " + string.Join("; ", janela.Problemas));

        var nivel = NivelPara(regras, janela.AcumuladoMm);
        var indemnizacao = nivel is null ? 0m : Math.Round(capitalAoa * nivel.Fraccao, 2);

        if (confirmacaoMm is { } c)
        {
            var divergencia = Math.Abs(janela.AcumuladoMm - c) / Math.Max(Math.Max(janela.AcumuladoMm, c), 1m);
            if (divergencia > toleranciaFontes && NivelPara(regras, c)?.Nome != nivel?.Nome)
                return new(EstadoAvaliacao.RequerAnalise, janela.AcumuladoMm, nivel, indemnizacao,
                    $"Fontes divergem {divergencia:P0} e a decisão muda: encaminhado para o Operador.");
        }

        return nivel is null
            ? new(EstadoAvaliacao.SemActivacao, janela.AcumuladoMm, null, 0, "Nenhum limiar atingido.")
            : new(EstadoAvaliacao.Aprovado, janela.AcumuladoMm, nivel, indemnizacao, $"Nível {nivel.Nome} atingido.");
    }
}
