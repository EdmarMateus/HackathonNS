using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Request;

public record CreateCasoRequest(Guid AgricultorId, Guid? ApoliceId, string? Assunto, string? Descricao);

public record MensagemCasoRequest(string? Texto, bool VisivelAgricultor);

public record DecisaoCasoRequest(TipoDecisaoCaso Tipo, string? Motivo);
