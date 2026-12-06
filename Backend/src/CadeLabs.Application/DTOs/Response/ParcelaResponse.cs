namespace CadeLabs.Application.DTOs.Response;

public record ParcelaResponse(Guid Id, Guid FazendaId, string Nome, string Cultura, decimal AreaHectares);
