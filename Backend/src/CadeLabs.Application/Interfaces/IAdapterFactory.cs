using CadeLabs.Domain.Entities;

namespace CadeLabs.Application.Interfaces;

/// <summary>Resolve o adaptador pela chave (FonteDados.TipoAdapter). Chave desconhecida: ADAPTADOR_DESCONHECIDO.</summary>
public interface IAdapterFactory
{
    IFonteClimaticaAdapter Criar(string tipoAdapter);
    IFonteClimaticaAdapter Criar(FonteDados fonte);
    IReadOnlyList<string> Disponiveis { get; }
}
