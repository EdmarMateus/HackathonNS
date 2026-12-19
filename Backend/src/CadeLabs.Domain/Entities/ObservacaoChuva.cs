using CadeLabs.Domain.Entities.Common;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Entities;

public class ObservacaoChuva : BaseEntity
{
    public Guid EstacaoId { get; set; }
    public DateOnly Data { get; set; }
    public decimal Milimetros { get; set; }
    public OrigemDados Fonte { get; set; }
    public DateTime RecebidoEm { get; set; } = DateTime.UtcNow;
    /// <summary>Identificador da leitura no sistema que a enviou (idempotência; fecho dos dados, D8). Nulo nas leituras antigas.</summary>
    public string? IdExterno { get; set; }
    /// <summary>Quando a leitura foi feita na origem (para a frescura: atraso até RecebidoEm). Nulo se não enviado.</summary>
    public DateTime? ObservadoEm { get; set; }
    /// <summary>Valor negativo ou acima do máximo diário (Anexo A.7): não conta para o índice até o INAMET o confirmar.</summary>
    public bool EmQuarentena { get; set; }
}
