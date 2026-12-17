namespace CadeLabs.Application.Configuracao;

/// <summary>Secção "Pagamentos" (opcional). Sem ela valem os valores por omissão.</summary>
public class OpcoesPagamentos
{
    /// <summary>Separação de funções (A7): quem criou o pagamento ou decidiu o evento não o autoriza. Por omissão ligada.</summary>
    public bool SeparacaoDeFuncoes { get; set; } = true;
}

/// <summary>Secção "Campo" (opcional): missões v2, evidências e idempotência.</summary>
public class OpcoesCampo
{
    /// <summary>Raio do check-in à parcela (B2), em metros; fora dele é só aviso.</summary>
    public int RaioCheckInMetros { get; set; } = 500;
    /// <summary>Tamanho máximo de cada evidência ou anexo (B3), em bytes.</summary>
    public long AnexoMaxBytes { get; set; } = 2 * 1024 * 1024;
    /// <summary>Máximo de evidências por missão e de anexos por caso (B3).</summary>
    public int AnexosMaxPorRecurso { get; set; } = 6;
    /// <summary>Dias que se guarda o resultado de uma Idempotency-Key (B5).</summary>
    public int IdempotenciaDias { get; set; } = 7;
}

/// <summary>Secção "Paineis" (opcional).</summary>
public class OpcoesPaineis
{
    /// <summary>Qualidade mínima (completude, %) por província no hub de dados (A11); abaixo fica marcada.</summary>
    public decimal LimiarQualidadeProvinciaPct { get; set; } = 80m;
    /// <summary>Tamanho máximo de página das listas.</summary>
    public int TamanhoMaximoPagina { get; set; } = 100;
}
