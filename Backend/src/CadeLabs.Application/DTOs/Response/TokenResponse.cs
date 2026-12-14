using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Response;

public record TokenResponse(string Token, string Tipo, DateTime ExpiraEm, PerfilUtilizador Perfil);
