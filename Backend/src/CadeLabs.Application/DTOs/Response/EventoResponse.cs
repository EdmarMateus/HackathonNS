using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Response;

public record EventoResponse(
    Guid Id,
    OrigemDados Fonte,
    TipoEvento Tipo,
    Provincia? Provincia,
    string Descricao,
    string PayloadJson,
    DateTime RecebidoEm);
