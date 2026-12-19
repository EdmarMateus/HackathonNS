using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.Interfaces;

/// <summary>Filtros opcionais dos painéis (A2). A província e a cultura aplicam-se a agricultores, fazendas e apólices; a campanha às
/// apólices, prémios e indemnizações (é da proposta ou, nas apólices antigas, do produto).</summary>
public record FiltroPainel(string? Campanha, Provincia? Provincia, Cultura? Cultura);

public record AgregadosPainel(
    int Agricultores, int AgricultoresHaMais30Dias, int Fazendas, int ProvinciasComFazendas,
    int ApolicesActivas, int ApolicesTotal, decimal PremiosEmitidos, decimal PremiosRecebidos,
    decimal IndemnizacoesPagas, int PagamentosIndemnizacao, int PedidosPendentes, int PedidosPrioritarios);

public record PontoMensal(int Ano, int Mes, decimal Valor);

public record AgregadoProvincia(Provincia Provincia, int Agricultores, int Fazendas, decimal AreaHa, int ApolicesActivas,
    decimal CapitalSegurado, decimal Premios, decimal Indemnizacoes);

public record AgregadoCultura(Cultura Cultura, int Fazendas);

/// <summary>Uma linha de lista com o agricultor, a fazenda e a parcela por trás de uma apólice ou proposta.</summary>
public record ContextoParcela(Guid AgricultorId, string AgricultorNome, Guid FazendaId, string FazendaNome, Provincia Provincia,
    string Municipio, Guid ParcelaId, string ParcelaNome);

public record LinhaAgricultor(Guid Id, string Nome, string? Telefone, string Email, Provincia? Provincia, string? Municipio, int Fazendas,
    decimal AreaHa, int ApolicesActivas, DateTime UltimaActividade);

public record FiltroLista(int Pagina, int Tamanho, string? Q, Provincia? Provincia);

public record LinhaProposta(Proposta Proposta, ContextoParcela Contexto, string ProdutoNome, bool CondicoesAceites, bool PremioConfirmado);

public record LinhaApolice(Apolice Apolice, ContextoParcela Contexto, string? ProdutoNome, int? ProdutoVersao, bool PremioConfirmado);

public record LinhaCobranca(PagamentoPremio Pagamento, Proposta Proposta, ContextoParcela Contexto);

public record LinhaPagamento(PagamentoIndemnizacao Pagamento, ContextoParcela Contexto, string? ApoliceReferencia, string ApoliceNumero,
    string? EventoReferencia);

public record LinhaEvento(EventoSinistro Evento, ContextoParcela Contexto, string ApoliceNumero, string? ApoliceReferencia,
    Guid? ProdutoId, string? ProdutoNome, int? ProdutoVersao);

public record FiltroEventos(int Pagina, int Tamanho, EstadoEventoSinistro? Estado, EstadoConsensoJanela? Consenso, Guid? ProdutoId,
    Provincia? Provincia, DateOnly? JanelaDe, DateOnly? JanelaAte, Guid? ApoliceId, string? Q, Guid? AgricultorId = null);

/// <summary>Itens candidatos à fila de trabalho (A3), cada fonte limitada; a prioridade e a ordem decidem-se no serviço.</summary>
public record CandidatosFila(
    IReadOnlyList<LinhaProposta> PropostasPorEmitir,
    IReadOnlyList<LinhaPagamento> PagamentosPendentes,
    IReadOnlyList<(Caso Caso, string AgricultorNome)> CasosPorTriar,
    IReadOnlyList<LinhaEvento> EventosPorDecidir,
    IReadOnlyList<(Missao Missao, string? ParcelaNome)> RelatoriosPorRever,
    IReadOnlyList<LinhaProposta> PropostasPorVistoriar);

/// <summary>Leituras agregadas dos painéis, listas e fila de trabalho. Tudo em consultas traduzidas para SQL (agrupamentos e junções no
/// servidor, paginação antes da projecção), nunca registo a registo.</summary>
/// <summary>Qualidade dos dados diários de um local num intervalo: dias com valor válido e observações em falta ou rejeitadas.</summary>
/// <summary>Missão com o contexto da parcela (ecrãs do inspector e do agricultor).</summary>
public record LinhaMissao(Missao Missao, ContextoParcela Contexto);

public record QualidadeLocal(Guid LocalId, Provincia Provincia, int DiasValidos, int EmFalta);

public interface IConsultasPaineis
{
    /// <summary>A11: por local com província e observações diárias no intervalo (agrupado no servidor).</summary>
    /// <summary>Missões não canceladas de um inspector ou nas parcelas de um agricultor, com contexto, até <paramref name="limite"/>.</summary>
    Task<IReadOnlyList<LinhaMissao>> MissoesAsync(Guid? inspectorId, Guid? agricultorId, int limite, CancellationToken ct);
    Task<IReadOnlyList<QualidadeLocal>> QualidadeLocaisAsync(DateOnly de, DateOnly ate, CancellationToken ct);

    Task<AgregadosPainel> ResumoAsync(FiltroPainel f, DateTime agoraUtc, CancellationToken ct);
    Task<(IReadOnlyList<PontoMensal> Emitidos, IReadOnlyList<PontoMensal> Recebidos)> EvolucaoAsync(FiltroPainel f, DateTime desdeUtc, CancellationToken ct);
    Task<IReadOnlyList<AgregadoProvincia>> PorProvinciaAsync(FiltroPainel f, CancellationToken ct);
    Task<IReadOnlyList<AgregadoCultura>> PorCulturaAsync(FiltroPainel f, CancellationToken ct);

    /// <param name="estadoActivo">true: só com apólice activa; false: só sem; null: todos.</param>
    Task<(IReadOnlyList<LinhaAgricultor> Itens, int Total)> AgricultoresAsync(FiltroLista f, bool? estadoActivo, CancellationToken ct);
    Task<(IReadOnlyList<LinhaProposta> Itens, int Total)> PropostasAsync(FiltroLista f, EstadoProposta? estado, Guid? produtoId, Guid? agricultorId, CancellationToken ct);
    Task<(IReadOnlyList<LinhaApolice> Itens, int Total)> ApolicesAsync(FiltroLista f, EstadoApolice? estado, Guid? produtoId, Guid? agricultorId, CancellationToken ct);
    Task<(IReadOnlyList<LinhaCobranca> Itens, int Total)> CobrancasAsync(FiltroLista f, EstadoCobranca? estado, DateOnly hoje, CancellationToken ct);
    Task<(IReadOnlyList<LinhaPagamento> Itens, int Total)> PagamentosAsync(FiltroLista f, EstadoPagamentoIndemnizacao? estado, CancellationToken ct);
    Task<LinhaPagamento?> PagamentoAsync(Guid id, CancellationToken ct);
    Task<(IReadOnlyList<LinhaEvento> Itens, int Total)> EventosAsync(FiltroEventos f, CancellationToken ct);

    /// <summary>Primeiro e último dia de cobertura (dias desde a sementeira) por produto: menor DiaInicio e maior DiaFim das fases.</summary>
    Task<IReadOnlyDictionary<Guid, (int Inicio, int Fim)>> VigenciaProdutosAsync(IReadOnlyCollection<Guid> produtoIds, CancellationToken ct);

    Task<CandidatosFila> CandidatosFilaAsync(int limitePorFonte, CancellationToken ct);

    /// <summary>Contexto (agricultor, fazenda, parcela) de uma parcela; null se não existir.</summary>
    Task<ContextoParcela?> ContextoAsync(Guid parcelaId, CancellationToken ct);

    /// <summary>Resolve uma referência legível para (tipo, id); null se não existir.</summary>
    Task<(string Tipo, Guid Id)?> ResolverReferenciaAsync(string referencia, CancellationToken ct);
}
