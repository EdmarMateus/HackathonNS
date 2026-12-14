using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Request;

/// <param name="Capital">Opcional. Por omissão: área da parcela × percentagem da cultura × capital por hectare do produto.</param>
/// <param name="ParcelaCulturaId">Qual das culturas da parcela se segura (consórcio). Alternativa: <paramref name="Cultura"/>.</param>
public record CreateCotacaoRequest(Guid ParcelaId, DateOnly DataSementeira, decimal? Capital, Guid? ParcelaCulturaId = null, Cultura? Cultura = null);
