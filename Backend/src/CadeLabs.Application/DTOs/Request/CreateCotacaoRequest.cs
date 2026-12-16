using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Request;

/// <param name="Capital">Opcional. Por omissão: área da parcela × percentagem da cultura × capital por hectare do produto.</param>
/// <param name="ParcelaCulturaId">Qual das culturas da parcela se segura (consórcio). Alternativa: <paramref name="Cultura"/>.</param>
/// <param name="ProdutoId">Opcional: um produto activo concreto (ex.: excesso de chuva). Por omissão: o de seca da cultura e região.</param>
public record CreateCotacaoRequest(Guid ParcelaId, DateOnly DataSementeira, decimal? Capital, Guid? ParcelaCulturaId = null, Cultura? Cultura = null,
    Guid? ProdutoId = null);
