using CadeLabs.Application.Interfaces;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Exceptions;

namespace CadeLabs.Infrastructure.Adapters;

/// <summary>
/// Resolve o adaptador pela chave (FonteDados.TipoAdapter) entre os registados no DI. Uma chave nova é um adaptador
/// registado mais configuração na fonte; não há nenhum if por nome de fonte.
/// </summary>
public class AdapterFactory(IEnumerable<IFonteClimaticaAdapter> adaptadores) : IAdapterFactory
{
    private readonly Dictionary<string, IFonteClimaticaAdapter> _porChave =
        adaptadores.ToDictionary(a => a.TipoAdapter, StringComparer.OrdinalIgnoreCase);

    public IReadOnlyList<string> Disponiveis => _porChave.Keys.Order().ToList();

    public IFonteClimaticaAdapter Criar(string tipoAdapter) =>
        _porChave.TryGetValue(tipoAdapter?.Trim() ?? "", out var a) ? a
            : throw new ValidacaoException("ADAPTADOR_DESCONHECIDO", "tipoAdapter",
                $"Não há adaptador \"{tipoAdapter}\". Disponíveis: {string.Join(", ", Disponiveis)}.");

    public IFonteClimaticaAdapter Criar(FonteDados fonte) =>
        string.IsNullOrWhiteSpace(fonte.TipoAdapter)
            ? throw new ValidacaoException("ADAPTADOR_EM_FALTA", "tipoAdapter", $"A fonte {fonte.Codigo} não tem TipoAdapter configurado.")
            : Criar(fonte.TipoAdapter);
}
