namespace CadeLabs.Domain.Rules;

public enum TipoRisco
{
    Seca,
    ExcessoChuva
}

public enum NivelSeveridade
{
    SemActivacao = 0,
    VinteECinco = 25,
    Cinquenta = 50,
    Cem = 100
}

public sealed record LimiteActivacao(decimal Racio, NivelSeveridade Nivel);

public sealed record RegraActivacao(TipoRisco Risco, IReadOnlyList<LimiteActivacao> Limites)
{
    public static RegraActivacao Padrao(TipoRisco risco) => risco switch
    {
        TipoRisco.Seca => new(risco,
        [
            new(0.80m, NivelSeveridade.VinteECinco),
            new(0.60m, NivelSeveridade.Cinquenta),
            new(0.40m, NivelSeveridade.Cem)
        ]),
        TipoRisco.ExcessoChuva => new(risco,
        [
            new(1.30m, NivelSeveridade.VinteECinco),
            new(1.50m, NivelSeveridade.Cinquenta),
            new(1.80m, NivelSeveridade.Cem)
        ]),
        _ => throw new ArgumentOutOfRangeException(nameof(risco))
    };
}

public sealed record ResultadoActivacao(NivelSeveridade Nivel, decimal Racio, string Motivo);

public static class MotorDeActivacao
{
    public static ResultadoActivacao Avaliar(TipoRisco risco, decimal precipitacaoMm, decimal referenciaMm,
        RegraActivacao? regra = null)
    {
        if (!Enum.IsDefined(risco))
            throw new ArgumentOutOfRangeException(nameof(risco));
        if (precipitacaoMm < 0 || referenciaMm <= 0)
            throw new ArgumentOutOfRangeException(nameof(precipitacaoMm), "A precipitação deve ser não negativa e a referência positiva.");

        regra ??= RegraActivacao.Padrao(risco);
        ValidarRegra(risco, regra);
        var racio = precipitacaoMm / referenciaMm;

        var activacao = risco == TipoRisco.Seca
            ? regra.Limites.Where(x => racio <= x.Racio).OrderBy(x => x.Racio).FirstOrDefault()
            : regra.Limites.Where(x => racio >= x.Racio).OrderByDescending(x => x.Racio).FirstOrDefault();

        return activacao is null
            ? new(NivelSeveridade.SemActivacao, racio, "O rácio não atingiu um limite de activação.")
            : new(activacao.Nivel, racio, $"Limite de {activacao.Racio:P0} atingido.");
    }

    private static void ValidarRegra(TipoRisco risco, RegraActivacao regra)
    {
        if (regra.Risco != risco || regra.Limites.Count == 0 ||
            regra.Limites.Any(x => x.Racio < 0 || x.Nivel == NivelSeveridade.SemActivacao) ||
            regra.Limites.Select(x => x.Racio).Distinct().Count() != regra.Limites.Count ||
            regra.Limites.Select(x => x.Nivel).Distinct().Count() != regra.Limites.Count)
            throw new ArgumentException("A regra deve conter limites únicos válidos para o risco indicado.", nameof(regra));
    }
}
