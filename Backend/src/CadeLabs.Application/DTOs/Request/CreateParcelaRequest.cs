namespace CadeLabs.Application.DTOs.Request;

public record CreateParcelaRequest(Guid FazendaId, string Nome, string Cultura, decimal AreaHectares);
