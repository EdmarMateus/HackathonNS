using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Response;

public record UtilizadorResponse(Guid Id, string Email, string NomeCompleto, PerfilUtilizador Perfil, Guid? AgricultorId,
    EstadoUtilizador Estado, DateTime CriadoEm, DateTime? UltimoLoginEm);

/// <summary>Quem sou: perfil, políticas que o perfil satisfaz e agricultorId (Cliente).</summary>
public record EuResponse(Guid? Id, string? Email, string NomeCompleto, PerfilUtilizador Perfil, Guid? AgricultorId, IReadOnlyList<string> Permissoes);

/// <summary>Tokens no corpo (o front está noutro domínio). O front guarda o access token só em memória.</summary>
public record SessaoResponse(string AccessToken, string Tipo, DateTime ExpiraEm, PerfilUtilizador Perfil);
