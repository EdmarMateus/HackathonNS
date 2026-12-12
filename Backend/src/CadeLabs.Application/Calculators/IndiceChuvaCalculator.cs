using CadeLabs.Application.Extensions;
using CadeLabs.Application.Models;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.Calculators;

/// <summary>
/// Índice de chuva acumulada por fase (função pura).
///   Acumulado ≥ Gatilho           → severidade 0 (sem perda)
///   Acumulado ≤ Saída             → severidade 1 (perda máxima)
///   entre os dois                 → severidade = (Gatilho − Acumulado) ÷ (Gatilho − Saída)
///   Valor = Capital × PesoCapital × severidade (arredondado a 2 casas)
/// A fase fecha quando tem leitura em todos os dias da janela. Se a janela terminou há mais de
/// <see cref="ToleranciaDiasDados"/> dias e ainda faltam leituras, a decisão fica suspensa.
/// </summary>
public static class IndiceChuvaCalculator
{
    public const int ToleranciaDiasDados = 10;

    public static ResultadoFase Avaliar(
        FaseCobertura fase,
        decimal capital,
        DateOnly dataSementeira,
        IEnumerable<(DateOnly Data, decimal Milimetros)> leituras,
        DateOnly hoje,
        string nomeEstacao)
    {
        var inicio = dataSementeira.AddDays(fase.DiaInicio);
        var fim = dataSementeira.AddDays(fase.DiaFim);
        var diasJanela = fase.DiaFim - fase.DiaInicio + 1;

        var naJanela = leituras.Where(l => l.Data >= inicio && l.Data <= fim).ToList();
        var acumulado = naJanela.Sum(l => l.Milimetros);
        var diasComDados = naJanela.Select(l => l.Data).Distinct().Count();

        var estado = diasComDados >= diasJanela
            ? EstadoAvaliacaoFase.Fechada
            : hoje > fim.AddDays(ToleranciaDiasDados)
                ? EstadoAvaliacaoFase.SuspensaDadosInsuficientes
                : EstadoAvaliacaoFase.EmObservacao;

        var (g, s) = (fase.GatilhoMm, fase.SaidaMm);
        var severidade = acumulado >= g ? 0m : acumulado <= s ? 1m : (g - acumulado) / (g - s);
        var maximo = Arredondar(capital * fase.PesoCapital);
        var valor = Arredondar(capital * fase.PesoCapital * severidade);
        var fechada = estado == EstadoAvaliacaoFase.Fechada;

        var passos = new List<string>
        {
            $"Janela: {inicio.ToData()} a {fim.ToData()} ({diasJanela} dias). Dias com dados: {diasComDados} de {diasJanela}.",
            $"Chuva acumulada na estação {nomeEstacao}: {acumulado.ToMm()} = {acumulado.ToLitros()} litros por metro quadrado.",
            $"Gatilho {g.ToMm()} (abaixo disto começa a pagar); saída {s.ToMm()} (igual ou abaixo disto paga o máximo).",
            acumulado >= g
                ? $"{acumulado.ToValor()} ≥ {g.ToValor()} → severidade 0%"
                : acumulado <= s
                    ? $"{acumulado.ToValor()} ≤ {s.ToValor()} → severidade 100%"
                    : $"Severidade = ({g.ToValor()} − {acumulado.ToValor()}) ÷ ({g.ToValor()} − {s.ToValor()}) = " +
                      $"{(g - acumulado).ToValor()} ÷ {(g - s).ToValor()} = {severidade.ToPercentagem()}",
            $"Valor = capital {capital.ToValor()} × peso {fase.PesoCapital.ToPercentagem()} × severidade {severidade.ToPercentagem()} = {valor.ToValor()} AOA" +
                (fechada ? "" : " (provisório: a fase ainda não fechou)")
        };

        var chuva = $"{acumulado.ToMm()} ({acumulado.ToLitros()} litros por metro quadrado)";
        var explicacao = estado switch
        {
            EstadoAvaliacaoFase.Fechada when acumulado >= g =>
                $"Choveu {chuva}, {(acumulado > g ? "acima do" : "igual ao")} gatilho de {g.ToMm()}, sem perda indemnizável.",
            EstadoAvaliacaoFase.Fechada when acumulado <= s =>
                $"Choveu só {chuva}, igual ou abaixo de {s.ToMm()}: seca grave. Recebe o máximo da fase: {maximo.ToValor()} AOA.",
            EstadoAvaliacaoFase.Fechada =>
                $"Choveu {chuva}, abaixo do gatilho de {g.ToMm()}. Recebe {valor.ToValor()} AOA.",
            EstadoAvaliacaoFase.SuspensaDadosInsuficientes =>
                $"Decisão suspensa: faltam dados de {diasJanela - diasComDados} dias da estação {nomeEstacao}. Nos dias com dados choveu {chuva}.",
            _ =>
                $"Em observação: até agora choveu {chuva} em {diasComDados} de {diasJanela} dias. Para não haver perda, a fase precisa de {g.ToMm()}."
        };

        return new ResultadoFase(inicio, fim, estado, acumulado, diasComDados, diasJanela,
            Math.Round(severidade, 4, MidpointRounding.AwayFromZero), maximo, fechada ? valor : 0m, explicacao, passos);
    }

    private static decimal Arredondar(decimal valor) => Math.Round(valor, 2, MidpointRounding.AwayFromZero);
}
