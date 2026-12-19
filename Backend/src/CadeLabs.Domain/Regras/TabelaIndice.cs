using CadeLabs.Domain.Exceptions;

namespace CadeLabs.Domain.Regras;

/// <summary>Seca ou excesso de chuva: os dois riscos do produto (Anexo A.1).</summary>
public enum TipoEventoIndice
{
    Seca = 1,
    Excesso = 2
}

/// <summary>Um nível da tabela de A.5. Seca: I abaixo de <paramref name="LimitePct"/>; excesso: I acima.</summary>
/// <param name="Grau">1 ligeiro, 2 moderado, 3 severo.</param>
/// <param name="LimitePct">Limite do índice, em % da normal.</param>
/// <param name="IndemnizacaoPct">% do capital seguro que este nível paga.</param>
public record NivelIndice(TipoEventoIndice Tipo, int Grau, decimal LimitePct, decimal IndemnizacaoPct)
{
    public string Nome => $"{(Tipo == TipoEventoIndice.Seca ? "Seca" : "Excesso")} {Grau switch { 1 => Tipo == TipoEventoIndice.Seca ? "ligeira" : "ligeiro", 2 => Tipo == TipoEventoIndice.Seca ? "moderada" : "moderado", _ => Tipo == TipoEventoIndice.Seca ? "severa" : "severo" }}";
    public decimal LimiteMm(decimal normalMm) => normalMm * LimitePct / 100m;
    public bool Atingido(decimal indicePct) => Tipo == TipoEventoIndice.Seca ? indicePct < LimitePct : indicePct > LimitePct;
}

/// <summary>
/// Tabela única de indemnizações (Anexo A.5), usada no risco, no prémio e nos eventos. I = chuva acumulada ÷ normal × 100.
/// Os limites pertencem ao lado sem evento: 75 % e 140 % não pagam; 60 % é seca ligeira; 160 % é excesso ligeiro.
/// </summary>
public record TabelaIndice(IReadOnlyList<NivelIndice> Niveis)
{
    public const string Invalida = "TABELA_INDEMNIZACAO_INVALIDA";

    public static decimal Indice(decimal acumuladoMm, decimal normalMm) =>
        normalMm > 0 ? acumuladoMm / normalMm * 100m : throw new ValidacaoException(Invalida, "normal", "A normal do período tem de ser maior que zero.");

    /// <summary>O nível mais grave atingido, ou nulo (sem evento).</summary>
    public NivelIndice? Avaliar(decimal indicePct) => Niveis.Where(n => n.Atingido(indicePct)).MaxBy(n => n.Grau);

    /// <summary>Fracção do capital (0 a 1) que o índice paga.</summary>
    public decimal Taxa(decimal indicePct) => (Avaliar(indicePct)?.IndemnizacaoPct ?? 0m) / 100m;

    public IEnumerable<NivelIndice> Seca => Niveis.Where(n => n.Tipo == TipoEventoIndice.Seca).OrderBy(n => n.Grau);
    public IEnumerable<NivelIndice> Excesso => Niveis.Where(n => n.Tipo == TipoEventoIndice.Excesso).OrderBy(n => n.Grau);

    /// <summary>A mesma tabela com os limites de seca mais baixos (alternativa de A.3: paga menos vezes, custa menos).</summary>
    public TabelaIndice ComSecaReduzida(decimal pontos) =>
        new TabelaIndice(Niveis.Select(n => n.Tipo == TipoEventoIndice.Seca ? n with { LimitePct = n.LimitePct - pontos } : n).ToList()).Validar();

    /// <summary>A mesma tabela sem o excesso de chuva (alternativa de A.3 "cobrir só a seca").</summary>
    public TabelaIndice SoSeca() => new TabelaIndice([.. Seca]).Validar();

    /// <summary>Seca desce com a gravidade e fica abaixo de 100 %; excesso sobe e fica acima; a indemnização nunca diminui com a gravidade. O excesso pode não estar coberto.</summary>
    public TabelaIndice Validar()
    {
        List<NivelIndice> seca = [.. Seca], excesso = [.. Excesso];
        var ok = seca.Count > 0 && Niveis.All(n => n.IndemnizacaoPct is > 0 and <= 100)
                 && seca[0].LimitePct <= 100 && seca[^1].LimitePct > 0 && (excesso.Count == 0 || excesso[0].LimitePct >= 100)
                 && seca.Zip(seca.Skip(1)).All(x => x.Second.LimitePct < x.First.LimitePct && x.Second.IndemnizacaoPct >= x.First.IndemnizacaoPct)
                 && excesso.Zip(excesso.Skip(1)).All(x => x.Second.LimitePct > x.First.LimitePct && x.Second.IndemnizacaoPct >= x.First.IndemnizacaoPct);
        return ok ? this : throw new ValidacaoException(Invalida, "niveis",
            "Tabela inválida: os limites da seca descem com a gravidade (até 100 %), os do excesso sobem (a partir de 100 %) e a indemnização não diminui.");
    }
}
