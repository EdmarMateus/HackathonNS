using CadeLabs.Application.Models;

namespace CadeLabs.Application.Interfaces;

/// <summary>
/// Traduz uma fonte de chuva para um contrato de observação (hoje observacao_v1). Uma fonte nova é uma FonteDados com
/// um <see cref="TipoAdapter"/> existente e o seu ConfigJson; os services só conhecem esta interface e o IAdapterFactory.
/// O adaptador conhece o formato; não valida regras de negócio (isso é do serviço de ingestão).
/// </summary>
public interface IFonteClimaticaAdapter
{
    /// <summary>Chave estável (ex.: "ImportadorFicheiro") guardada em FonteDados.TipoAdapter.</summary>
    string TipoAdapter { get; }

    Task<LeituraFonte> LerAsync(PedidoLeitura pedido, CancellationToken ct);
}
