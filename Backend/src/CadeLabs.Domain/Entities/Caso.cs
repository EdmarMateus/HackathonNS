using CadeLabs.Domain.Entities.Common;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Entities;

/// <summary>Processo de análise (PR-0001…) aberto pelo motor, pelo agricultor ou por um funcionário.</summary>
public class Caso : BaseEntity, IComReferencia
{
    /// <summary>Referência legível (A1), atribuída na gravação; única.</summary>
    public string? Referencia { get; set; }
    /// <summary>Prazo de resposta ao agricultor (A9); calculado na submissão a partir da prioridade.</summary>
    public DateTime? PrazoResposta { get; set; }
    /// <summary>Código do assunto no catálogo assuntoCaso (A9); null nos casos antigos e nos automáticos.</summary>
    public string? AssuntoCodigo { get; set; }
    public DateTime? SubmetidoEm { get; set; }
    /// <summary>Classificação dada na triagem (texto livre curto, ex.: "Seca confirmada no terreno").</summary>
    public string? Classificacao { get; set; }
    public DateTime? TriadoEm { get; set; }
    public string? TriadoPor { get; set; }

    public int Sequencia { get; set; }
    public string Numero { get; set; } = string.Empty;
    public TipoCaso Tipo { get; set; }
    public EstadoCaso Estado { get; set; } = EstadoCaso.Aberto;
    public PrioridadeCaso Prioridade { get; set; } = PrioridadeCaso.Normal;
    /// <summary>Porque a prioridade subiu (ex.: alerta do GGPEN na mesma província). O alerta nunca muda o valor a pagar.</summary>
    public string? MotivoPrioridade { get; set; }
    public OrigemCaso Origem { get; set; }
    public Guid AgricultorId { get; set; }
    public Guid? ApoliceId { get; set; }
    public string Assunto { get; set; } = string.Empty;
    public string Descricao { get; set; } = string.Empty;
}

/// <summary>Entrada da linha do tempo de um caso.</summary>
public class CasoEvento : BaseEntity
{
    public Guid CasoId { get; set; }
    public DateTime Em { get; set; } = DateTime.UtcNow;
    public string Autor { get; set; } = string.Empty;
    public PerfilActor Perfil { get; set; }
    public TipoEventoCaso Tipo { get; set; }
    public string Texto { get; set; } = string.Empty;
    public bool VisivelAgricultor { get; set; }
}
