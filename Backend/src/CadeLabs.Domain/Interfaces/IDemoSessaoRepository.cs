using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Interfaces;

public record ParcelaDemo(Parcela Parcela, string Agricultor, string Fazenda);

/// <summary>Apólice real em vigor que se pode levar à demonstração.</summary>
public record ApoliceReal(Guid Id, string Numero, string Parcela, string Agricultor, Cultura? Cultura);

/// <summary>Proposta real já aceite pelo cliente e ainda sem apólice.</summary>
public record PropostaPorConcluir(Guid Id, string? Referencia, string Parcela, string Agricultor, Cultura Cultura, EstadoProposta Estado, decimal Premio);

/// <summary>Um dia da chuva injectada e o cenário de onde veio.</summary>
public record ChuvaDemo(DateOnly Data, decimal Mm, string Cenario);

/// <summary>Dados do modo demonstração: só toca em apólices DEMO-…, propostas PROP-DEMO-…, observações da fonte DEMO e,
/// nas apólices reais, nos eventos EVT-DEMO-….</summary>
public interface IDemoSessaoRepository
{
    /// <summary>Parcelas com contorno no mapa.</summary>
    Task<IReadOnlyList<ParcelaDemo>> ParcelasMarcadasAsync(CancellationToken ct);
    /// <summary>Apólices DEMO e as reais que já têm chuva injectada.</summary>
    Task<IReadOnlyList<Apolice>> ApolicesAsync(CancellationToken ct);
    /// <summary>Apólice DEMO, ou real em vigor e com o período gravado.</summary>
    Task<Apolice?> ApoliceAsync(Guid id, CancellationToken ct);
    /// <summary>As apólices reais mais recentes que ainda não estão em demonstração.</summary>
    Task<IReadOnlyList<ApoliceReal>> ApolicesReaisAsync(int limite, CancellationToken ct);
    Task<IReadOnlyList<PropostaPorConcluir>> PropostasPorConcluirAsync(int limite, CancellationToken ct);
    Task<Notificacao?> NotificacaoDoEventoAsync(Guid apoliceId, CancellationToken ct);
    Task<IReadOnlyList<ChuvaDemo>> ChuvaAsync(string numero, CancellationToken ct);
    /// <summary>Substitui a chuva injectada na apólice.</summary>
    Task GravarChuvaAsync(string numero, Guid? localId, double latitude, double longitude, string cenario, IReadOnlyDictionary<DateOnly, decimal> dias, DateTime em, CancellationToken ct);
    Task ApagarDiasAsync(string numero, DateOnly inicio, DateOnly fim, CancellationToken ct);
    /// <summary>Apaga os eventos da demonstração desta apólice (numa real, só os EVT-DEMO-…), com pagamentos, decisões, duplicados e avisos, para se poder avaliar outra vez.</summary>
    Task LimparEventosAsync(Guid apoliceId, CancellationToken ct);
    /// <summary>Apaga as apólices e propostas DEMO (todas, ou só as da parcela), os eventos da demonstração nas reais e a chuva injectada. Devolve quantas apólices apagou.</summary>
    Task<int> LimparAsync(Guid? parcelaId, CancellationToken ct);
}
