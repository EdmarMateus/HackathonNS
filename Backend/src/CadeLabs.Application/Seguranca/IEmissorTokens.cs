using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.Seguranca;

public record TokenAcessoEmitido(string Token, DateTime ExpiraEm);

/// <summary>Assina os access tokens (implementado na API, onde vive a chave).</summary>
public interface IEmissorTokens
{
    /// <summary>sessaoId e familiaId só para contas registadas (permitem recusar logo o token de uma sessão revogada).</summary>
    TokenAcessoEmitido EmitirAcesso(string sub, PerfilUtilizador perfil, string nome, Guid? agricultorId,
        Guid? sessaoId = null, Guid? familiaId = null);
}

/// <summary>Nomes das políticas que um perfil satisfaz (a matriz vive na API).</summary>
public interface IMatrizPermissoes
{
    IReadOnlyList<string> Para(PerfilUtilizador perfil);
}
