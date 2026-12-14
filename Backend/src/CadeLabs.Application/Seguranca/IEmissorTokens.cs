using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.Seguranca;

public record TokenAcessoEmitido(string Token, DateTime ExpiraEm);

/// <summary>Assina os access tokens (implementado na API, onde vive a chave).</summary>
public interface IEmissorTokens
{
    TokenAcessoEmitido EmitirAcesso(string sub, PerfilUtilizador perfil, string nome, Guid? agricultorId);
}

/// <summary>Nomes das políticas que um perfil satisfaz (a matriz vive na API).</summary>
public interface IMatrizPermissoes
{
    IReadOnlyList<string> Para(PerfilUtilizador perfil);
}
