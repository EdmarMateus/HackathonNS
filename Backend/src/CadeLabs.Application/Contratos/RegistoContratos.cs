using CadeLabs.Domain.Exceptions;

namespace CadeLabs.Application.Contratos;

public class RegistoContratos(IEnumerable<IContratoObservacao> contratos) : IRegistoContratos
{
    private readonly Dictionary<string, IContratoObservacao> _porNome =
        contratos.ToDictionary(c => c.Nome, StringComparer.OrdinalIgnoreCase);

    public IReadOnlyList<string> Nomes => _porNome.Keys.Order().ToList();

    public IContratoObservacao Obter(string nome) =>
        _porNome.TryGetValue(nome?.Trim() ?? "", out var c) ? c
            : throw new ValidacaoException("CONTRATO_DESCONHECIDO", "contrato",
                $"Contrato \"{nome}\" desconhecido. Contratos aceites: {string.Join(", ", Nomes)}.");
}
