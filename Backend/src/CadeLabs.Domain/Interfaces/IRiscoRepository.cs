using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Interfaces;

/// <summary>Capital em risco num período: apólices em vigor e propostas com o prémio pedido ou pago.</summary>
public record LinhaAcumulacao(string CelulaCodigo, Provincia Provincia, decimal Capital, int Contratos);

/// <summary>Totais da série diária de uma estação.</summary>
public record ResumoSerieEstacao(Guid LocalId, DateOnly Primeira, DateOnly Ultima, int Registos, int DiasValidos);

public interface IRiscoRepository
{
    /// <summary>Um resumo por estação INAMET com leituras diárias gravadas.</summary>
    Task<IReadOnlyList<ResumoSerieEstacao>> ResumoSeriesAsync(CancellationToken ct);
    /// <summary>Estações INAMET validadas que têm série diária gravada.</summary>
    Task<IReadOnlyList<LocalObservacao>> EstacoesComSerieAsync(CancellationToken ct);
    /// <summary>Chuva diária válida (nunca suspeita, rejeitada nem simulada) da estação. Um dia em falta não aparece.</summary>
    Task<IReadOnlyDictionary<DateOnly, decimal>> SerieDiariaAsync(Guid localId, DateOnly inicio, DateOnly fim, CancellationToken ct);
    /// <summary>Muda quando os dados da estação mudam.</summary>
    Task<string> VersaoSerieAsync(Guid localId, CancellationToken ct);

    Task<RiscoLocalizacao?> GetAsync(string referencia, Cultura cultura, string periodo, string versaoParametros, string versaoDados, CancellationToken ct);
    Task<IReadOnlyList<RiscoLocalizacao>> ListAsync(string versaoParametros, CancellationToken ct);
    Task AddAsync(RiscoLocalizacao risco, CancellationToken ct);
    /// <summary>Deixa de acompanhar um risco que não chegou a ser gravado.</summary>
    void Esquecer(RiscoLocalizacao risco);

    /// <summary>Capital por célula e província nas coberturas que começam nesta data; <paramref name="excepto"/> é a proposta em avaliação.</summary>
    Task<IReadOnlyList<LinhaAcumulacao>> AcumulacaoAsync(DateOnly periodoInicio, Guid? excepto, CancellationToken ct);

    Task<IReadOnlyList<Endosso>> ListEndossosAsync(Guid apoliceId, CancellationToken ct);
    Task AddEndossoAsync(Endosso endosso, CancellationToken ct);
}
