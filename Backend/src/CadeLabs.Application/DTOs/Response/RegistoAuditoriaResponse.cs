namespace CadeLabs.Application.DTOs.Response;

public record RegistoAuditoriaResponse(
    Guid Id,
    DateTime Em,
    string Perfil,
    string Actor,
    string Accao,
    string Entidade,
    Guid? EntidadeId,
    string Detalhe);
