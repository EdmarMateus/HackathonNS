using CadeLabs.Domain.Entities.Common;

namespace CadeLabs.Domain.Entities;

/// <summary>Alteração a uma apólice emitida (Anexo A.4). A apólice nunca muda: fica aqui o que mudou, porquê e quem registou. Imutável.</summary>
public class Endosso : BaseEntity
{
    public Guid ApoliceId { get; set; }
    /// <summary>1, 2, 3… dentro da apólice.</summary>
    public int Numero { get; set; }
    public string Motivo { get; set; } = string.Empty;
    /// <summary>Lista de { campo, antes, depois } em JSON.</summary>
    public string AlteracoesJson { get; set; } = "[]";
    public string RegistadoPor { get; set; } = string.Empty;
    public DateTime RegistadoEm { get; set; }
}
