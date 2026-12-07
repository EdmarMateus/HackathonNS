using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Request;

public record CreateParcelaRequest(Guid FazendaId, string Nome, Cultura Cultura, decimal AreaHectares);
