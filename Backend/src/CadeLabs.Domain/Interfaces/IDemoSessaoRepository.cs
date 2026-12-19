using CadeLabs.Domain.Entities;

namespace CadeLabs.Domain.Interfaces;

public record ParcelaDemo(Parcela Parcela, string Agricultor, string Fazenda);

/// <summary>Um dia da chuva injectada e o cenário de onde veio.</summary>
public record ChuvaDemo(DateOnly Data, decimal Mm, string Cenario);

/// <summary>Dados do modo demonstração: só toca em apólices DEMO-…, propostas PROP-DEMO-… e observações da fonte DEMO.</summary>
public interface IDemoSessaoRepository
{
    /// <summary>Parcelas com contorno no mapa.</summary>
    Task<IReadOnlyList<ParcelaDemo>> ParcelasMarcadasAsync(CancellationToken ct);
    Task<IReadOnlyList<Apolice>> ApolicesAsync(CancellationToken ct);
    Task<Notificacao?> NotificacaoDoEventoAsync(Guid apoliceId, CancellationToken ct);
    Task<IReadOnlyList<ChuvaDemo>> ChuvaAsync(string numero, CancellationToken ct);
    /// <summary>Substitui a chuva injectada na apólice.</summary>
    Task GravarChuvaAsync(string numero, Guid? localId, double latitude, double longitude, string cenario, IReadOnlyDictionary<DateOnly, decimal> dias, DateTime em, CancellationToken ct);
    Task ApagarDiasAsync(string numero, DateOnly inicio, DateOnly fim, CancellationToken ct);
    /// <summary>Apaga os eventos da apólice DEMO, com pagamentos, decisões, duplicados e avisos, para se poder avaliar outra vez.</summary>
    Task LimparEventosAsync(Guid apoliceId, CancellationToken ct);
    /// <summary>Apaga as apólices e propostas DEMO (todas, ou só as da parcela) e a chuva injectada. Devolve quantas apólices apagou.</summary>
    Task<int> LimparAsync(Guid? parcelaId, CancellationToken ct);
}
