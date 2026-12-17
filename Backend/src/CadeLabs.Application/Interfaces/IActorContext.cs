using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.Interfaces;

/// <summary>Quem fez o pedido, tirado do token (claims sub, perfil, agricultorId e name). Sem token: Sistema.</summary>
public interface IActorContext
{
    /// <summary>Perfil registado na auditoria (Cliente aparece como Agricultor).</summary>
    PerfilActor Perfil { get; }
    string Nome { get; }

    /// <summary>Claim "sub" do token; null para o Sistema.</summary>
    string? Sub => null;

    /// <summary>Claim "agricultorId": só preenchida para o perfil Cliente.</summary>
    Guid? AgricultorId => null;

    /// <summary>Claim "sid": sessão de uma conta registada; null nos tokens do emissor local e no X-Demo-Perfil.</summary>
    Guid? SessaoId => null;

    /// <summary>
    /// A7: a pessoa autenticada quando o pedido corre em nome do Sistema (POST /eventos/…: a auditoria fica "Sistema", como antes).
    /// Só a separação de funções a usa, para saber quem gerou ou decidiu um evento.
    /// </summary>
    string? NomeAutenticado => null;
    string? SubAutenticado => null;
}
