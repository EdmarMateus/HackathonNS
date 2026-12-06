namespace CadeLabs.Application.DTOs.Response;

public record FazendaResponse(Guid Id, Guid AgricultorId, string Nome, string Provincia, string Municipio, string? Localizacao, decimal AreaHectares);
