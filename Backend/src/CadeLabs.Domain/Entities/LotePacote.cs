using CadeLabs.Domain.Entities.Common;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Entities;

/// <summary>
/// Um pacote de ficheiros entregue de uma vez (ex.: um zip com uma pasta por província e um CSV por estação).
/// Cada ficheiro é um <see cref="LoteImportacao"/> próprio, com relatório próprio; o pacote guarda a lista (pasta, província
/// lida do nome da pasta, lote) e o resumo. Único por fonte + hash (receber o mesmo pacote duas vezes devolve o mesmo).
/// </summary>
public class LotePacote : BaseEntity
{
    public Guid FonteDadosId { get; set; }
    /// <summary>Mapeamento base (preset) com que os ficheiros são lidos, depois de confirmado pela inspecção de cada um.</summary>
    public Guid MapeamentoId { get; set; }
    public string Nome { get; set; } = string.Empty;
    /// <summary>SHA-256 da lista ordenada "pasta/nome:hash" dos ficheiros (o zip pode mudar sem os ficheiros mudarem).</summary>
    public string HashSha256 { get; set; } = string.Empty;
    public DateTime RecebidoEm { get; set; }
    public string RecebidoPor { get; set; } = string.Empty;
    public EstadoPacote Estado { get; set; } = EstadoPacote.Recebido;
    /// <summary>Ficheiros do pacote em JSON: caminho, pasta, província da pasta, lote.</summary>
    public string FicheirosJson { get; set; } = "[]";
    /// <summary>Resumo da última validação/aceitação (estações, período, completude, alertas), em JSON.</summary>
    public string? ResumoJson { get; set; }
    /// <summary>Último trabalho em segundo plano do pacote (validação ou aceitação).</summary>
    public Guid? TrabalhoId { get; set; }
}
