namespace CadeLabs.Application.DTOs.Request;

public record CreateFazendaRequest(Guid AgricultorId, string Nome, string Provincia, string Municipio, string? Localizacao, decimal AreaHectares);
