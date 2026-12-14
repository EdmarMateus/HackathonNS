namespace CadeLabs.Api.Seguranca;

/// <summary>
/// Secção "Autenticacao". Arranca sem nada configurado. Os segredos (ChaveAssinatura, EmissorLocal:Senha) vêm só de
/// variáveis de ambiente (Autenticacao__ChaveAssinatura) ou user-secrets, nunca do appsettings nem do repositório.
/// </summary>
public class OpcoesAutenticacao
{
    /// <summary>Chave HMAC dos tokens (≥ 32 bytes; texto ou "base64:..."). Vazia → efémera (dev) ou guardada na BD (produção).</summary>
    public string? ChaveAssinatura { get; set; }
    public string Emissor { get; set; } = "cadelabs-api";
    public string Audiencia { get; set; } = "cadelabs";
    public int MinutosValidade { get; set; } = 60;
    public OpcoesEmissorLocal EmissorLocal { get; set; } = new();
    /// <summary>Limite por IP dos endpoints públicos (emissão de tokens).</summary>
    public int PedidosPublicosPorMinuto { get; set; } = 20;
}

public class OpcoesEmissorLocal
{
    /// <summary>null → activo só em Development/Testing. Em produção só com true e Senha configurada.</summary>
    public bool? Activo { get; set; }
    public string? Senha { get; set; }
}
