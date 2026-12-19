using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.Calculators.Indicadores;

/// <param name="Disponivel">Falso quando o índice não pode ser calculado (ex.: SPI sem série histórica).</param>
/// <param name="Valor">Valor do índice na unidade do índice (mm, dias…).</param>
public record ResultadoIndicador(bool Disponivel, decimal Valor, string? Motivo = null);

/// <summary>
/// Um índice calculado a partir das leituras diárias (mm) de uma fonte de chuva (estação ou célula da grelha).
/// O motor não sabe de onde vêm as leituras: mesma chuva diária → mesmo índice → mesma decisão.
/// </summary>
public interface IIndicador
{
    TipoIndice Tipo { get; }
    string Nome { get; }
    /// <summary>"mm", "dias"…</summary>
    string Unidade { get; }
    /// <summary>Verdadeiro se valores MAIORES são piores (CDD); falso se valores MENORES são piores (chuva acumulada).</summary>
    bool MaiorEPior { get; }
    /// <summary>Uma frase: porque este índice foi escolhido para a fase.</summary>
    string Porque { get; }

    /// <param name="leituras">Leituras diárias; um dia sem leitura é "em falta" (nunca é zero).</param>
    ResultadoIndicador Calcular(IReadOnlyCollection<(DateOnly Data, decimal Milimetros)> leituras, DateOnly inicio, DateOnly fim);

    /// <summary>0 = sem perda, 1 = perda máxima. Gatilho = onde começa a pagar; saída = onde paga o máximo.</summary>
    decimal Severidade(decimal valor, decimal gatilho, decimal saida);
}

public static class CatalogoIndicadores
{
    public static readonly IIndicador AcumuladaMm = new IndicadorAcumuladaMm();
    public static readonly IIndicador Cdd = new IndicadorCdd();
    public static readonly IIndicador Spi = new IndicadorSpi();
    public static readonly IIndicador ExcessoMm = new IndicadorExcessoMm();

    public static IIndicador Para(TipoIndice tipo) => tipo switch
    {
        TipoIndice.Cdd => Cdd,
        TipoIndice.Spi => Spi,
        TipoIndice.ExcessoMm => ExcessoMm,
        _ => AcumuladaMm
    };
}

/// <summary>Soma da chuva na janela (o que o motor já fazia).</summary>
public sealed class IndicadorAcumuladaMm : IIndicador
{
    public TipoIndice Tipo => TipoIndice.AcumuladaMm;
    public string Nome => "chuva acumulada";
    public string Unidade => "mm";
    public bool MaiorEPior => false;
    public string Porque => "mede se choveu o suficiente na fase; a planta precisa de uma quantidade mínima de água em cada fase.";

    public ResultadoIndicador Calcular(IReadOnlyCollection<(DateOnly Data, decimal Milimetros)> leituras, DateOnly inicio, DateOnly fim) =>
        new(true, leituras.Where(l => l.Data >= inicio && l.Data <= fim).Sum(l => l.Milimetros));

    public decimal Severidade(decimal p, decimal gatilho, decimal saida) =>
        p >= gatilho ? 0m : p <= saida ? 1m : (gatilho - p) / (gatilho - saida);
}

/// <summary>
/// CDD: maior sequência de dias SEGUIDOS com menos de <see cref="LimiarDiaSecoMm"/> mm, dentro da janela.
/// Um dia sem leitura QUEBRA a sequência (não se assume seco nem chuvoso). Se faltarem muitos dias, é a regra do
/// mínimo de dados do produto que suspende a fase, como na chuva acumulada.
/// </summary>
public sealed class IndicadorCdd : IIndicador
{
    public const decimal LimiarDiaSecoMm = 1m;

    public TipoIndice Tipo => TipoIndice.Cdd;
    public string Nome => "dias secos seguidos (CDD)";
    public string Unidade => "dias";
    public bool MaiorEPior => true;
    public string Porque => "mede o maior período seguido sem chuva útil (menos de 1 mm por dia); mesmo com chuva total suficiente, " +
                            "uma pausa longa na floração estraga a colheita.";

    public ResultadoIndicador Calcular(IReadOnlyCollection<(DateOnly Data, decimal Milimetros)> leituras, DateOnly inicio, DateOnly fim)
    {
        var porDia = leituras.Where(l => l.Data >= inicio && l.Data <= fim)
            .GroupBy(l => l.Data).ToDictionary(g => g.Key, g => g.Sum(x => x.Milimetros));
        int maior = 0, actual = 0;
        for (var d = inicio; d <= fim; d = d.AddDays(1))
        {
            if (porDia.TryGetValue(d, out var mm) && mm < LimiarDiaSecoMm)
                maior = Math.Max(maior, ++actual);
            else
                actual = 0; // dia chuvoso ou dia em falta: a sequência acaba
        }
        return new ResultadoIndicador(true, maior);
    }

    public decimal Severidade(decimal dias, decimal gatilho, decimal saida) =>
        dias <= gatilho ? 0m : dias >= saida ? 1m : (dias - gatilho) / (saida - gatilho);
}

/// <summary>SPI: só a interface. Precisa de 30 anos de série histórica da estação, que ainda não temos.</summary>
public sealed class IndicadorSpi : IIndicador
{
    public const string MotivoIndisponivel = "Indicador ainda não disponível: falta a série histórica da estação.";

    public TipoIndice Tipo => TipoIndice.Spi;
    public string Nome => "índice padronizado de precipitação (SPI)";
    public string Unidade => "desvios-padrão";
    public bool MaiorEPior => false;
    public string Porque => "compara a chuva com o histórico do próprio local, por isso serve para regiões com climas diferentes.";

    public ResultadoIndicador Calcular(IReadOnlyCollection<(DateOnly Data, decimal Milimetros)> leituras, DateOnly inicio, DateOnly fim) =>
        new(false, 0m, MotivoIndisponivel);

    public decimal Severidade(decimal valor, decimal gatilho, decimal saida) => 0m;
}

/// <summary>Excesso de chuva acumulada na janela: paga quando a chuva ultrapassa o gatilho e atinge 100% na saída.</summary>
public sealed class IndicadorExcessoMm : IIndicador
{
    public TipoIndice Tipo => TipoIndice.ExcessoMm;
    public string Nome => "excesso de chuva acumulada";
    public string Unidade => "mm";
    public bool MaiorEPior => true;
    public string Porque => "mede se choveu em excesso na fase; água a mais encharca o solo, apodrece raízes e estraga a colheita.";

    public ResultadoIndicador Calcular(IReadOnlyCollection<(DateOnly Data, decimal Milimetros)> leituras, DateOnly inicio, DateOnly fim) =>
        new(true, leituras.Where(l => l.Data >= inicio && l.Data <= fim).Sum(l => l.Milimetros));

    public decimal Severidade(decimal p, decimal gatilho, decimal saida) =>
        p <= gatilho ? 0m : p >= saida ? 1m : (p - gatilho) / (saida - gatilho);
}
