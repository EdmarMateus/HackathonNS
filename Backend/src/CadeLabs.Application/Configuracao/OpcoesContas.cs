namespace CadeLabs.Application.Configuracao;

/// <summary>
/// Contas de utilizador (secção "Autenticacao"). Arranca sem nada configurado. As palavras-passe do Gestor inicial e
/// dos utilizadores de demonstração só vêm de variáveis de ambiente ou user-secrets, nunca do appsettings.
/// </summary>
public class OpcoesContas
{
    /// <summary>Iterações PBKDF2-HMAC-SHA256 das novas palavras-passe (os hashes antigos sobem ao entrar).</summary>
    public int IteracoesPbkdf2 { get; set; } = 600_000;
    /// <summary>Mínimo de caracteres da palavra-passe do Cliente (agricultor).</summary>
    public int MinimoCaracteresCliente { get; set; } = 6;
    /// <summary>Mínimo de caracteres das contas internas (Gestor, Operador, Inspector).</summary>
    public int MinimoCaracteresInterno { get; set; } = 10;
    /// <summary>Validade de cada refresh token (renovado em cada rotação).</summary>
    public int DiasValidadeRefresh { get; set; } = 7;
    /// <summary>
    /// Segundos depois de uma rotação em que o refresh antigo ainda pode aparecer sem revogar a família (pedidos de
    /// renovação simultâneos). Recebe 401 RENOVACAO_CONCORRENTE e nenhum token. 0 = sem tolerância (qualquer reutilização revoga).
    /// </summary>
    public int SegundosToleranciaRenovacao { get; set; }
    /// <summary>Palavras que, sem os dígitos e símbolos à volta, não podem ser a palavra-passe.</summary>
    public string[] PalavrasProibidas { get; set; } =
        ["password", "palavrapasse", "senha", "qwerty", "azerty", "admin", "cadelabs", "nossa", "seguro", "angola", "letmein", "bemvindo"];
    public OpcoesGestorInicial GestorInicial { get; set; } = new();
    public OpcoesDemoContas Demo { get; set; } = new();
}

public class OpcoesGestorInicial
{
    public string? Email { get; set; }
    public string? PalavraPasse { get; set; }
}

/// <summary>Utilizadores de demonstração (um por perfil) e emissor local de tokens. Desligado por omissão.</summary>
public class OpcoesDemoContas
{
    public bool Activo { get; set; }
    /// <summary>Palavra-passe comum aos utilizadores de demonstração. Sem ela: aleatória e escrita no log só em desenvolvimento.</summary>
    public string? PalavraPasse { get; set; }
}
