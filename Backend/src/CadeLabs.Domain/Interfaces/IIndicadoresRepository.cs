using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Interfaces;

/// <summary>Linhas simples (sem tracking) para calcular os indicadores do painel.</summary>
public record ApoliceIndicador(Guid ApoliceId, Guid AgricultorId, Guid FazendaId, Guid ParcelaId, Provincia Provincia,
    EstadoApolice Estado, decimal Capital, decimal PremioTotal, bool PremioRecebido);

public record IndemnizacaoIndicador(Guid ApoliceId, Provincia Provincia, EstadoIndemnizacao Estado, decimal Valor);

public record EstacaoIndicador(Guid Id, string Nome, Provincia Provincia, DateOnly? UltimaLeitura, int DiasComDadosJanela);

public record DadosIndicadores(
    IReadOnlyList<ApoliceIndicador> Apolices,
    IReadOnlyList<IndemnizacaoIndicador> Indemnizacoes,
    IReadOnlyList<EstacaoIndicador> Estacoes,
    int AlertasGgpenActivos,
    IReadOnlyDictionary<TipoCaso, int> CasosAbertosPorTipo);

public interface IIndicadoresRepository
{
    /// <param name="janelaDe">Início da janela de qualidade de dados das estações (inclusive).</param>
    /// <param name="janelaAte">Fim da janela (inclusive).</param>
    /// <param name="alertasDesde">Alertas GGPEN recebidos a partir deste instante contam como activos.</param>
    Task<DadosIndicadores> CarregarAsync(Provincia? provincia, DateOnly janelaDe, DateOnly janelaAte, DateTime alertasDesde, CancellationToken ct);
}
