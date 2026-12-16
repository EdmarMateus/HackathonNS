using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.DTOs.Response;

public record UtilizadorResponse(Guid Id, string Email, string NomeCompleto, PerfilUtilizador Perfil, Guid? AgricultorId,
    EstadoUtilizador Estado, DateTime CriadoEm, DateTime? UltimoLoginEm);

/// <summary>Quem sou: perfil, políticas que o perfil satisfaz e agricultorId (Cliente).</summary>
public record EuResponse(Guid? Id, string? Email, string NomeCompleto, PerfilUtilizador Perfil, Guid? AgricultorId, IReadOnlyList<string> Permissoes);

/// <summary>
/// Tokens no corpo (o front está noutro domínio e os cookies de terceiros não são fiáveis). O front guarda o access token
/// só em memória; o refresh token troca-se em /auth/renovar e muda em cada renovação.
/// </summary>
public record SessaoResponse(string AccessToken, string Tipo, DateTime ExpiraEm, PerfilUtilizador Perfil,
    string RefreshToken, DateTime RefreshExpiraEm);

/// <summary>Página numerada (1, 2, …). Total = número de itens com os filtros, em todas as páginas.</summary>
public record PaginaNumeradaResponse<T>(IReadOnlyList<T> Itens, int Pagina, int Tamanho, int Total);
