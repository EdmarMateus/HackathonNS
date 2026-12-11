namespace CadeLabs.Application.DTOs.Request;

/// <param name="Capital">Opcional. Por omissão: área da parcela × capital por hectare do produto.</param>
public record CreateApoliceRequest(Guid ParcelaId, DateOnly DataSementeira, decimal? Capital);
