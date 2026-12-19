using CadeLabs.Domain.Exceptions;

namespace CadeLabs.Domain.Regras;

/// <summary>Dia fixo do ano, guardado nos parâmetros como MMDD (1 de Novembro = 1101).</summary>
public readonly record struct DiaMes(int Mes, int Dia)
{
    public static DiaMes DeMmdd(decimal valor)
    {
        var v = (int)valor;
        int mes = v / 100, dia = v % 100;
        // Ano não bissexto: 29 de Fevereiro não existe em todas as campanhas.
        if (v != valor || mes is < 1 or > 12 || dia < 1 || dia > DateTime.DaysInMonth(2001, mes))
            throw new ValidacaoException(PeriodoCobertura.Invalido, "periodo", $"Data inválida no parâmetro: {valor} (formato MMDD, ex.: 1101).");
        return new(mes, dia);
    }

    public int Mmdd => Mes * 100 + Dia;
    public DateOnly Em(int ano) => new(ano, Mes, Dia);
}

/// <summary>Período de cobertura de uma região e cultura: datas fixas, iguais para todas as apólices da região (Anexo A.1). Pode atravessar o ano.</summary>
public readonly record struct PeriodoCobertura(DiaMes Inicio, DiaMes Fim)
{
    public const string Invalido = "PERIODO_COBERTURA_INVALIDO";

    public bool AtravessaAno => Fim.Mmdd < Inicio.Mmdd;
    /// <summary>Ex.: "1101-0331", para as chaves de cache.</summary>
    public string Chave => $"{Inicio.Mmdd:0000}-{Fim.Mmdd:0000}";

    /// <summary>Datas do período que começa no ano indicado.</summary>
    public (DateOnly Inicio, DateOnly Fim) Datas(int anoInicio) => (Inicio.Em(anoInicio), Fim.Em(anoInicio + (AtravessaAno ? 1 : 0)));

    /// <summary>O primeiro período em que ainda se pode aderir: a venda fecha <paramref name="diasFecho"/> dias antes do início (A.4).</summary>
    public (DateOnly Inicio, DateOnly Fim) ProximoAVenda(DateOnly hoje, int diasFecho)
    {
        var p = Datas(hoje.Year - 1);
        for (var ano = hoje.Year; hoje > p.Inicio.AddDays(-diasFecho); ano++) p = Datas(ano);
        return p;
    }
}
