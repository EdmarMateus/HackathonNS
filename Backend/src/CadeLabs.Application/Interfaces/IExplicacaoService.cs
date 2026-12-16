using CadeLabs.Application.DTOs.Response;

namespace CadeLabs.Application.Interfaces;

public interface IExplicacaoService
{
    Task<ExplicacaoResponse> GetAsync(Guid apoliceId, CancellationToken ct);

    /// <summary>Explicação em cadeia (T5): tipo = proposta, apolice ou evento.</summary>
    Task<ExplicacaoCadeiaResponse> ExplicarAsync(string tipo, Guid id, CancellationToken ct);

    /// <summary>Explicação de uma cotação sem proposta (não grava nada): os mesmos parâmetros de POST /cotacoes.</summary>
    Task<ExplicacaoCadeiaResponse> ExplicarCotacaoAsync(Guid parcelaId, Guid? produtoId, decimal? capital, DateOnly? dataSementeira, CancellationToken ct);
}
