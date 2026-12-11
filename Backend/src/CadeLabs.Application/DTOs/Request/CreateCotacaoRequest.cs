namespace CadeLabs.Application.DTOs.Request;

/// <param name="Capital">Opcional. Por omissão: área da parcela × capital por hectare do produto.</param>
public record CreateCotacaoRequest(Guid ParcelaId, DateOnly DataSementeira, decimal? Capital);
