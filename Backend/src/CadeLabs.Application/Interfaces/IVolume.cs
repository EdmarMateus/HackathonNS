using CadeLabs.Application.Trabalhos;
using CadeLabs.Application.Uploads;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.Interfaces;

/// <summary>Observação reduzida ao necessário para agregar (projecção, sem a entidade inteira).</summary>
public record ObservacaoLeve(Guid FonteDadosId, Guid LocalObservacaoId, Guid VersaoId, DateOnly Inicio, DateOnly Fim,
    Granularidade Granularidade, decimal? Milimetros, DateTime IngeridaEm, QualidadeObservacao Qualidade = QualidadeObservacao.Actualizado,
    EstadoQualidadeObservacao EstadoQualidade = EstadoQualidadeObservacao.Valida);

/// <summary>Leitura e escrita das tabelas pré-calculadas (pêntadas e climatologia).</summary>
public interface IRepositorioVolume
{
    Task<IReadOnlyList<(Guid LocalId, Guid FonteId)>> ParesComObservacoesAsync(Guid? fonteId, Guid? localId, CancellationToken ct);
    Task<IReadOnlyList<ObservacaoLeve>> ObservacoesAsync(Guid localId, Guid fonteId, CancellationToken ct);
    Task<IReadOnlyDictionary<Guid, EstadoVersao>> EstadosVersoesAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct);
    /// <summary>Apaga e volta a escrever as pêntadas do par (numa transacção): uma observação revertida desaparece daqui também.</summary>
    Task SubstituirAcumuladosAsync(Guid localId, Guid fonteId, IReadOnlyList<AcumuladoPentada> linhas, CancellationToken ct);
    Task<IReadOnlyList<AcumuladoPentada>> AcumuladosAsync(Guid localId, Guid fonteId, int anoInicio, int anoFim, CancellationToken ct);
    Task<IReadOnlyList<(Guid LocalId, Guid FonteId)>> ParesComAcumuladosAsync(Guid? fonteId, Guid? localId, CancellationToken ct);
    Task SubstituirClimatologiaAsync(Guid localId, Guid fonteId, int anoInicio, int anoFim, IReadOnlyList<ClimatologiaPentada> linhas, CancellationToken ct);
    Task<IReadOnlyList<ClimatologiaPentada>> ClimatologiaAsync(Guid localId, Guid? fonteId, CancellationToken ct);
}

/// <summary>Linha de exportação (projecção). Só observações de ficheiros com uso Livre.</summary>
public record LinhaExportacao(string FonteCodigo, string Versao, string LocalCodigo, string LocalTipo, double Latitude, double Longitude,
    DateOnly Inicio, DateOnly Fim, Granularidade Granularidade, decimal? Milimetros, QualidadeObservacao Qualidade, string HashOrigem);

/// <summary>Consultas de leitura com projecções (nunca entidades inteiras).</summary>
public interface IConsultasVolume
{
    Task<IReadOnlyList<ObservacaoLeve>> JanelaAsync(Guid localId, Guid? fonteId, DateOnly inicio, DateOnly fim, CancellationToken ct);
    Task<IReadOnlyList<ObservacaoLeve>> MapaAsync(Guid fonteId, DateOnly inicio, DateOnly fim, CancellationToken ct);
    IAsyncEnumerable<LinhaExportacao> ExportarAsync(Guid? fonteId, Guid? localId, DateOnly inicio, DateOnly fim, CancellationToken ct);
    Task<int> ContarRestritasAsync(Guid? fonteId, Guid? localId, DateOnly inicio, DateOnly fim, CancellationToken ct);
}
