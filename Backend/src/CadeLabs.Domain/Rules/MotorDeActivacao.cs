using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Rules;

public sealed record LimiteActivacao(decimal Racio, NivelSeveridadeEnum Nivel);

public sealed record RegraActivacao(TipoRiscoEnum Risco, IReadOnlyList<LimiteActivacao> Limites)
{
    public static RegraActivacao Padrao(TipoRiscoEnum risco) => risco switch
    {
        TipoRiscoEnum.Seca => new(risco,
        [
            new(0.80m, NivelSeveridadeEnum.VinteECinco),
            new(0.60m, NivelSeveridadeEnum.Cinquenta),
            new(0.40m, NivelSeveridadeEnum.Cem)
        ]),
        TipoRiscoEnum.ExcessoChuva => new(risco,
        [
            new(1.30m, NivelSeveridadeEnum.VinteECinco),
            new(1.50m, NivelSeveridadeEnum.Cinquenta),
            new(1.80m, NivelSeveridadeEnum.Cem)
        ]),
        _ => throw new ArgumentOutOfRangeException(nameof(risco))
    };
}

public sealed record ResultadoActivacao(NivelSeveridadeEnum Nivel, decimal Racio, string Motivo);

public static class MotorDeActivacao
{
    public static ResultadoActivacao Avaliar(TipoRiscoEnum risco, decimal precipitacaoMm, decimal referenciaMm,
        RegraActivacao? regra = null)
    {
        if (!Enum.IsDefined(risco))
            throw new ArgumentOutOfRangeException(nameof(risco));
        if (precipitacaoMm < 0 || referenciaMm <= 0)
            throw new ArgumentOutOfRangeException(nameof(precipitacaoMm), "A precipitação deve ser não negativa e a referência positiva.");

        regra ??= RegraActivacao.Padrao(risco);
        ValidarRegra(risco, regra);
        var racio = precipitacaoMm / referenciaMm;

        var activacao = risco == TipoRiscoEnum.Seca
            ? regra.Limites.Where(x => racio <= x.Racio).OrderBy(x => x.Racio).FirstOrDefault()
            : regra.Limites.Where(x => racio >= x.Racio).OrderByDescending(x => x.Racio).FirstOrDefault();

        return activacao is null
            ? new(NivelSeveridadeEnum.SemActivacao, racio, "O rácio não atingiu um limite de activação.")
            : new(activacao.Nivel, racio, $"Limite de {activacao.Racio:P0} atingido.");
    }

    private static void ValidarRegra(TipoRiscoEnum risco, RegraActivacao regra)
    {
        if (regra.Risco != risco || regra.Limites.Count == 0 ||
            regra.Limites.Any(x => x.Racio < 0 || x.Nivel == NivelSeveridadeEnum.SemActivacao) ||
            regra.Limites.Select(x => x.Racio).Distinct().Count() != regra.Limites.Count ||
            regra.Limites.Select(x => x.Nivel).Distinct().Count() != regra.Limites.Count)
            throw new ArgumentException("A regra deve conter limites únicos válidos para o risco indicado.", nameof(regra));
    }
}
