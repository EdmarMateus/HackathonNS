using CadeLabs.Domain.Entities.Common;

namespace CadeLabs.Domain.Entities;

/// <summary>
/// Chuva acumulada por pêntada, local e fonte, pré-calculada por trabalho (nunca em cada pedido).
/// Milimetros soma só os dias com valor; nulo se nenhum tiver (nunca zero a partir de falta).
/// Quem precisa da pêntada completa filtra por CompletudePct = 100.
/// </summary>
public class AcumuladoPentada : BaseEntity
{
    public Guid LocalObservacaoId { get; set; }
    public Guid FonteDadosId { get; set; }
    public DateOnly Inicio { get; set; }
    public DateOnly Fim { get; set; }
    /// <summary>1 a 72 (seis pêntadas por mês: 1–5, 6–10, 11–15, 16–20, 21–25, 26–fim).</summary>
    public int PentadaDoAno { get; set; }
    public decimal? Milimetros { get; set; }
    public int DiasComDado { get; set; }
    public int DiasEsperados { get; set; }
    public decimal CompletudePct { get; set; }
    /// <summary>A pêntada veio publicada pela fonte (não somada a partir de dias).</summary>
    public bool Publicada { get; set; }
    public DateTime CalculadoEm { get; set; }
}
