namespace CadeLabs.Application.DTOs.Request;

/// <summary>Leitura diária de chuva de uma estação INAMET.</summary>
public record ChuvaInametRequest(Guid EstacaoId, DateOnly Data, decimal Milimetros);
