using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.Calculators;

/// <summary>Validação do formato da conta de pagamento e prazo em dias úteis (A.6). Funções puras.</summary>
public static class ContaPagamentoCalculator
{
    /// <summary>Sem espaços nem hífens, em maiúsculas; no pagamento móvel sem o indicativo 244.</summary>
    public static string Normalizar(TipoContaPagamento tipo, string? numero)
    {
        var n = new string((numero ?? "").Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant();
        return tipo == TipoContaPagamento.MulticaixaExpress && n.Length == 12 && n.StartsWith("244", StringComparison.Ordinal) ? n[3..] : n;
    }

    /// <summary>Erro a mostrar, ou nulo. IBAN angolano: AO + 23 algarismos, com os dígitos de controlo certos. Móvel: 9 algarismos, a começar por 9.</summary>
    public static string? Erro(TipoContaPagamento tipo, string numero) => tipo switch
    {
        TipoContaPagamento.Iban when numero.Length != 25 || !numero.StartsWith("AO", StringComparison.Ordinal) || !numero[2..].All(char.IsAsciiDigit)
            => "O IBAN angolano tem AO seguido de 23 algarismos.",
        TipoContaPagamento.Iban when Resto97(numero) != 1 => "O IBAN não é válido: confirme os algarismos.",
        TipoContaPagamento.MulticaixaExpress when numero.Length != 9 || numero[0] != '9' || !numero.All(char.IsAsciiDigit)
            => "O número do Multicaixa Express tem 9 algarismos e começa por 9.",
        _ => null
    };

    /// <summary>Resto da divisão por 97 do IBAN (ISO 13616): 1 num IBAN válido.</summary>
    private static int Resto97(string iban)
    {
        var resto = 0;
        foreach (var ch in iban[4..] + iban[..4])
            resto = char.IsDigit(ch) ? (resto * 10 + (ch - '0')) % 97 : (resto * 100 + (ch - 'A' + 10)) % 97;
        return resto;
    }

    /// <summary>Segunda a sexta; os feriados não contam (não há calendário).</summary>
    public static DateOnly SomarDiasUteis(DateOnly data, int dias)
    {
        while (dias > 0)
            if ((data = data.AddDays(1)).DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday)) dias--;
        return data;
    }
}
