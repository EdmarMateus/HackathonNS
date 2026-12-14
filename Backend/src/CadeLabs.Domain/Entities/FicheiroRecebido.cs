using CadeLabs.Domain.Entities.Common;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Entities;

/// <summary>Ficheiro bruto recebido, guardado tal como chegou (imutável), identificado pelo SHA-256. Único por hash.</summary>
public class FicheiroRecebido : BaseEntity
{
    public string Hash { get; set; } = string.Empty;
    public string Nome { get; set; } = string.Empty;
    /// <summary>Contrato com que foi lido (ex.: "observacao_v1"). Permite reprocessar com outro mapeamento.</summary>
    public string Contrato { get; set; } = string.Empty;
    public byte[] Conteudo { get; set; } = [];
    public DateTime RecebidoEm { get; set; }
    public string RecebidoPor { get; set; } = string.Empty;
    public long TamanhoBytes { get; set; }
    /// <summary>Restrito: entra nos cálculos, mas as observações deste ficheiro nunca saem em exportações.</summary>
    public UsoPermitido UsoPermitido { get; set; } = UsoPermitido.Restrito;
}
