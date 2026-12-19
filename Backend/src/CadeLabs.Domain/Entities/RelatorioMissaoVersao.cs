using CadeLabs.Domain.Entities.Common;

namespace CadeLabs.Domain.Entities;

/// <summary>
/// Relatório v2 da missão (B4). Há no máximo um rascunho (Versao 0, EnviadoEm nulo) por missão; cada envio grava uma versão nova
/// (1, 2, …) imutável.
/// </summary>
public class RelatorioMissaoVersao : BaseEntity
{
    public Guid MissaoId { get; set; }
    public int Versao { get; set; }
    public string? FaseCultura { get; set; }
    public decimal? ExtensaoDanosPct { get; set; }
    public string? CausaProvavel { get; set; }
    public string? Observacoes { get; set; }
    public string? Recomendacao { get; set; }
    /// <summary>Vistoria de proposta: o Inspector confirmou no local os dados declarados? Null nas outras missões.</summary>
    public bool? DadosConfirmados { get; set; }
    public DateTime? EnviadoEm { get; set; }
    public string? EnviadoPor { get; set; }
    /// <summary>Complemento a que esta versão responde, se for o caso.</summary>
    public Guid? ComplementoId { get; set; }
}

/// <summary>Revisão do relatório pelo staff (B4): aprovação ou pedido de complemento ao Inspector.</summary>
public class ComplementoMissao : BaseEntity
{
    public Guid MissaoId { get; set; }
    public int VersaoRevista { get; set; }
    public bool Aprovado { get; set; }
    public string Texto { get; set; } = string.Empty;
    public string RevistoPor { get; set; } = string.Empty;
    public DateTime RevistoEm { get; set; }
    public DateTime? RespondidoEm { get; set; }
    public int? VersaoResposta { get; set; }
}
