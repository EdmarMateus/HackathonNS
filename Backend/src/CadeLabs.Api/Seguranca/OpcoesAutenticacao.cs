namespace CadeLabs.Api.Seguranca;

/// <summary>
/// Secção "Autenticacao". Arranca sem nada configurado. Os segredos (ChaveAssinatura, EmissorLocal:Senha) vêm só de
/// variáveis de ambiente (Autenticacao__ChaveAssinatura) ou user-secrets, nunca do appsettings nem do repositório.
/// </summary>
public class OpcoesAutenticacao
{
    /// <summary>Chave HMAC dos tokens (≥ 32 bytes; texto ou "base64:..."). Vazia → efémera (dev) ou guardada na BD (produção).</summary>
    public string? ChaveAssinatura { get; set; }
    /// <summary>Chave anterior (só valida), para rodar a chave da configuração sem invalidar os tokens em curso.</summary>
    public string? ChaveAssinaturaAnterior { get; set; }
    public string Emissor { get; set; } = "cadelabs-api";
    public string Audiencia { get; set; } = "cadelabs";
    /// <summary>Validade dos access tokens (curta: as sessões renovam-se com o refresh token).</summary>
    public int MinutosValidade { get; set; } = 15;
    public OpcoesEmissorLocal EmissorLocal { get; set; } = new();
    /// <summary>Limite por IP dos endpoints públicos (emissão de tokens).</summary>
    public int PedidosPublicosPorMinuto { get; set; } = 20;
    /// <summary>Chave guardada na BD: de quantos em quantos segundos cada instância relê as chaves (rotação noutra instância). 0 desliga.</summary>
    public int SegundosRecargaChaves { get; set; } = 60;
}

/// <summary>O emissor local só existe com Autenticacao:Demo:Activo; fora de Development/Testing exige ainda a Senha.</summary>
public class OpcoesEmissorLocal
{
    public string? Senha { get; set; }
}
