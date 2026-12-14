using CadeLabs.Domain.Entities.Common;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Entities;

/// <summary>
/// Trabalho em segundo plano, numa fila em tabela (sobrevive a reinícios: o plano gratuito do Render adormece o serviço).
/// Um worker reclama-o (EmCurso até BloqueadoAte); se o processo morrer, o prazo expira e outro worker retoma-o.
/// Os executores são idempotentes: repetir um trabalho não duplica dados.
/// </summary>
public class TrabalhoSegundoPlano : BaseEntity
{
    public TipoTrabalho Tipo { get; set; }
    public EstadoTrabalho Estado { get; set; } = EstadoTrabalho.Pendente;
    /// <summary>0 a 100.</summary>
    public int Progresso { get; set; }
    /// <summary>Última mensagem (o que está a fazer, ou porque falhou).</summary>
    public string Mensagem { get; set; } = string.Empty;
    public string CriadoPor { get; set; } = string.Empty;
    public string EntradaJson { get; set; } = "{}";
    public string? ResultadoJson { get; set; }
    public int Tentativas { get; set; }
    public DateTime? ProximaTentativa { get; set; }
    /// <summary>O mesmo pedido com a mesma chave devolve o trabalho existente em vez de criar outro.</summary>
    public string? ChaveIdempotencia { get; set; }
    public DateTime? IniciadoEm { get; set; }
    public DateTime? TerminadoEm { get; set; }
    /// <summary>Prazo da posse pelo worker que o está a correr. Expirado = o worker morreu; outro pode retomá-lo.</summary>
    public DateTime? BloqueadoAte { get; set; }
    public string? Worker { get; set; }
    public bool CancelamentoPedido { get; set; }
    /// <summary>Token de concorrência: dois workers não reclamam o mesmo trabalho.</summary>
    public Guid Versao { get; set; } = Guid.NewGuid();
}
