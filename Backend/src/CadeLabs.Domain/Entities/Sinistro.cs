using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Entities;

public sealed class Sinistro
{
    private Sinistro() { }

    public static Sinistro Criar(Guid id, Guid apoliceId, TipoRiscoEnum tipoRisco, EstadoSinistroEnum estado,
        NivelSeveridadeEnum nivel, DateTimeOffset inicio, DateTimeOffset fim, string chaveIdempotencia,
        decimal? acumuladoMm, string motivo, string evidenciaJson, int versaoRegras,
        decimal? indemnizacao, DateTimeOffset registadoEm) => new()
        {
            Id = id,
            ApoliceId = apoliceId,
            TipoRisco = tipoRisco,
            Estado = estado,
            NivelSeveridade = nivel,
            InicioPeriodo = inicio,
            FimPeriodo = fim,
            ChaveIdempotencia = chaveIdempotencia,
            AcumuladoMm = acumuladoMm,
            Motivo = motivo,
            EvidenciaJson = evidenciaJson,
            VersaoRegras = versaoRegras,
            ValorIndemnizacaoAoa = indemnizacao,
            RegistadoEm = registadoEm
        };

    public void Decidir(bool aprovado, string motivo)
    { Estado = aprovado ? EstadoSinistroEnum.Aprovado : EstadoSinistroEnum.Rejeitado; Motivo = motivo; }
    public void MarcarPago() { Estado = EstadoSinistroEnum.Pago; }

    public Guid Id { get; internal set; }
    public Guid ApoliceId { get; internal set; }
    public TipoRiscoEnum TipoRisco { get; internal set; }
    public EstadoSinistroEnum Estado { get; internal set; }
    public NivelSeveridadeEnum NivelSeveridade { get; internal set; }
    public DateTimeOffset InicioPeriodo { get; internal set; }
    public DateTimeOffset FimPeriodo { get; internal set; }
    public string ChaveIdempotencia { get; internal set; } = null!;
    public decimal? AcumuladoMm { get; internal set; }
    public string Motivo { get; internal set; } = null!;
    public string EvidenciaJson { get; internal set; } = null!;
    public int VersaoRegras { get; internal set; }
    public decimal? ValorIndemnizacaoAoa { get; internal set; }
    public DateTimeOffset RegistadoEm { get; internal set; }
}
