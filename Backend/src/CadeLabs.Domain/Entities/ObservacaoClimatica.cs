using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Entities;

public sealed class ObservacaoClimatica
{
    private ObservacaoClimatica() { }

    public static ObservacaoClimatica Criar(Guid id, Guid? parcelaId, string fonte, string versaoDataset,
        string indicador, decimal latitude, decimal longitude, DateTimeOffset inicio, DateTimeOffset fim,
        decimal? valor, string unidade, EstadoFinalizacaoEnum finalizacao, decimal? valorOriginal,
        string unidadeOriginal, string checksum, string qualidade, string? referenciaOrigem, DateTimeOffset recebidaEm) => new()
        {
            Id = id,
            ParcelaId = parcelaId,
            Fonte = fonte,
            VersaoDataset = versaoDataset,
            Indicador = indicador,
            Latitude = latitude,
            Longitude = longitude,
            InicioPeriodo = inicio,
            FimPeriodo = fim,
            Valor = valor,
            Unidade = unidade,
            EstadoFinalizacao = finalizacao,
            ValorOriginal = valorOriginal,
            UnidadeOriginal = unidadeOriginal,
            Checksum = checksum,
            Qualidade = qualidade,
            ReferenciaOrigem = referenciaOrigem,
            RecebidaEm = recebidaEm
        };

    public Guid Id { get; internal set; }
    public Guid? ParcelaId { get; internal set; }
    public string Fonte { get; internal set; } = null!;
    public string VersaoDataset { get; internal set; } = null!;
    public string Indicador { get; internal set; } = null!;
    public decimal Latitude { get; internal set; }
    public decimal Longitude { get; internal set; }
    public DateTimeOffset InicioPeriodo { get; internal set; }
    public DateTimeOffset FimPeriodo { get; internal set; }
    public decimal? Valor { get; internal set; }
    public string Unidade { get; internal set; } = null!;
    public EstadoFinalizacaoEnum EstadoFinalizacao { get; internal set; }
    public decimal? ValorOriginal { get; internal set; }
    public string UnidadeOriginal { get; internal set; } = null!;
    public string Checksum { get; internal set; } = null!;
    public string Qualidade { get; internal set; } = null!;
    public string? ReferenciaOrigem { get; internal set; }
    public DateTimeOffset RecebidaEm { get; internal set; }
}
