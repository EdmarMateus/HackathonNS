namespace CadeLabs.Application.Onboarding;

public enum Severidade { Erro = 1, Aviso = 2 }

/// <summary>Uma verificação do relatório: código estável, contagem e alguns exemplos (linha e valor).</summary>
public record ItemRelatorio(string Codigo, Severidade Severidade, int Contagem, string Descricao, IReadOnlyList<string> Exemplos);

/// <summary>Junta ocorrências por código: conta todas e guarda só os primeiros exemplos.</summary>
public sealed class ColectorOcorrencias(int maxExemplos)
{
    private readonly Dictionary<string, (Severidade S, string Descricao, int N, List<string> Exemplos)> _itens = new();
    private readonly List<string> _ordem = [];

    public void Erro(string codigo, string descricao, string exemplo) => Add(codigo, Severidade.Erro, descricao, exemplo);
    public void Aviso(string codigo, string descricao, string exemplo) => Add(codigo, Severidade.Aviso, descricao, exemplo);

    private void Add(string codigo, Severidade s, string descricao, string exemplo)
    {
        if (!_itens.TryGetValue(codigo, out var i)) { i = (s, descricao, 0, []); _ordem.Add(codigo); }
        if (i.Exemplos.Count < maxExemplos) i.Exemplos.Add(exemplo);
        _itens[codigo] = (i.S, i.Descricao, i.N + 1, i.Exemplos);
    }

    public bool TemErros => _itens.Values.Any(i => i.S == Severidade.Erro);

    public IReadOnlyList<ItemRelatorio> Itens =>
        _ordem.Select(c => (c, _itens[c])).OrderBy(x => x.Item2.S)
            .Select(x => new ItemRelatorio(x.c, x.Item2.S, x.Item2.N, x.Item2.Descricao, x.Item2.Exemplos)).ToList();

    /// <summary>Erros no formato da ValidacaoException (um campo por código, com os exemplos).</summary>
    public Dictionary<string, string[]> ErrosPorCodigo() =>
        Itens.Where(i => i.Severidade == Severidade.Erro)
            .ToDictionary(i => i.Codigo, i => new[] { $"{i.Codigo}: {i.Descricao} ({i.Contagem}×)" }.Concat(i.Exemplos).ToArray());
}
