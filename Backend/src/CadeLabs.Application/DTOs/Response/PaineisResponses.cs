using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Regras;

namespace CadeLabs.Application.DTOs.Response;

// ---------- Comuns ----------

public record RefResponse(Guid Id, string Nome);

public record ProdutoRefResponse(Guid Id, string Nome, int Versao);

public record VigenciaResponse(DateOnly Inicio, DateOnly Fim);

/// <summary>Etapa de um fluxo (proposta, pagamento, caso): Concluida, Actual, Pendente ou Falhada.</summary>
public record EtapaResponse(string Codigo, string Nome, string Estado, DateTime? Em)
{
    /// <summary>Texto para o Cliente (casos).</summary>
    public string? TextoCliente { get; init; }
    /// <summary>Texto para o staff (casos).</summary>
    public string? TextoStaff { get; init; }
}

/// <summary>Para onde o front navega para tratar um item: recurso, id e caminho da API.</summary>
public record RotaRecursoResponse(string Recurso, Guid? Id, string Caminho);

// ---------- A1 ----------

public record ReferenciaResolvidaResponse(string Referencia, string Tipo, Guid Id, RotaRecursoResponse Rota);

// ---------- A2 ----------

public record TotalVariacaoResponse(int Total, decimal? VariacaoPct);
public record FazendasPainelResponse(int Total, int Provincias);
public record ApolicesActivasPainelResponse(int Total, decimal PctCarteira);
public record PremiosPainelResponse(decimal Emitido, decimal Recebido, decimal PctConfirmado, string Moeda = "AOA");
public record IndemnizacoesPainelResponse(decimal Total, int Pagamentos, string Moeda = "AOA");
public record PedidosPendentesPainelResponse(int Total, int Prioritarios);
public record FiltrosPainelResponse(string? Campanha, string? Provincia, string? Cultura);

public record PontoEvolucaoResponse(string Mes, decimal PremiosEmitidos, decimal PremiosRecebidos);

public record EvolucaoPainelResponse(int Meses, IReadOnlyList<PontoEvolucaoResponse> Serie, decimal TotalEmitidos, decimal TotalRecebidos,
    FiltrosPainelResponse Filtros, DateTime GeradoEm, string Moeda = "AOA");

public record DistribuicaoProvinciaResponse(string Codigo, string Nome, int Agricultores, int Fazendas, decimal AreaHa, int ApolicesActivas,
    decimal CapitalSegurado, decimal Premios, decimal Indemnizacoes, decimal? SinistralidadePct);

public record DistribuicaoCulturaResponse(string Cultura, string Nome, int Fazendas, decimal Pct);

public record DistribuicaoPainelResponse(IReadOnlyList<DistribuicaoProvinciaResponse> PorProvincia, IReadOnlyList<DistribuicaoCulturaResponse> PorCultura,
    FiltrosPainelResponse Filtros, DateTime GeradoEm, string Moeda = "AOA");

// ---------- A3 ----------

public record ItemFilaResponse(string? Referencia, string Tipo, string ClienteOuAmbito, string Assunto, DateOnly? Prazo, PrioridadeFila Prioridade,
    string PrioridadeNome, string Estado, RotaRecursoResponse Rota, DateTime CriadoEm);

public record ContagemFilaResponse(int Total, IReadOnlyDictionary<string, int> PorTipo, IReadOnlyDictionary<string, int> PorPrioridade,
    int CasosETriagem, DateTime GeradoEm);

// ---------- A4 ----------

public record AgricultorListaItemResponse(Guid Id, string Nome, string? Contacto, string? Provincia, string? ProvinciaNome, string? Municipio,
    int Fazendas, decimal AreaHa, int ApolicesActivas, DateTime UltimaActividade, string Estado);

public record FazendaFichaResponse(FazendaResponse Fazenda, IReadOnlyList<ParcelaResponse> Parcelas);


// ---------- A5 ----------

public record PropostaListaItemResponse(Guid Id, string? Referencia, RefResponse Agricultor, RefResponse Fazenda, RefResponse Parcela,
    string Provincia, ProdutoRefResponse Produto, decimal Capital, decimal Premio, VigenciaResponse Vigencia, EstadoProposta Estado,
    string EstadoNome, IReadOnlyList<EtapaResponse> Etapas, DateTime CriadaEm, string Moeda = "AOA",
    EstadoVistoria? EstadoVistoria = null, string? EstadoVistoriaNome = null);

public record ApoliceListaItemResponse(Guid Id, string? Referencia, string Numero, RefResponse Agricultor, RefResponse Fazenda, RefResponse Parcela,
    string Provincia, ProdutoRefResponse? Produto, decimal Capital, decimal Premio, VigenciaResponse Vigencia, EstadoApolice Estado,
    string EstadoNome, EstadoCoberturaApolice EstadoCobertura, string EstadoCoberturaNome, IReadOnlyList<EtapaResponse> Etapas,
    DateTime CriadaEm, string Moeda = "AOA");

// ---------- A6 ----------

public record CobrancaItemResponse(Guid Id, Guid PropostaId, string? PropostaReferencia, RefResponse Agricultor, string Provincia, decimal Valor,
    string? ReferenciaPagamento, EstadoCobranca Estado, string EstadoNome, MetodoPagamento? Metodo, DateTime PedidoEm, DateTime? ConfirmadoEm,
    DateOnly ExpiraEm, string Moeda = "AOA");

/// <summary>Cobrança do prémio vista pelo Cliente dono (A6). Estado: PorPedir, Pendente, Paga, Expirada ou Excepcao.</summary>
public record PagamentoPropostaResponse(Guid PropostaId, string? PropostaReferencia, Guid? PagamentoId, decimal Valor, string? ReferenciaPagamento,
    IReadOnlyList<MetodoPagamento> MetodosDisponiveis, string Estado, MetodoPagamento? Metodo, DateTime? PagoEm, bool Simulado, string Moeda = "AOA");

// ---------- A7 ----------

public record PagamentoListaItemResponse(Guid Id, string? Referencia, RefResponse Agricultor, string Provincia, Guid ApoliceId,
    string? ApoliceReferencia, Guid EventoId, string? EventoReferencia, decimal Valor, EstadoPagamentoIndemnizacao Estado, string EstadoNome,
    string CriadoPor, DateTime CriadoEm, string Moeda = "AOA")
{
    /// <summary>Prazo-alvo (A.6): dias úteis desde a aprovação.</summary>
    public DateOnly? Prazo { get; init; }
    public DateTime? EnviadoEm { get; init; }
    public DateTime? RecebidoEm { get; init; }
    /// <summary>Conta do cliente, mascarada.</summary>
    public string? ContaDestino { get; init; }
}

public record CalculoPagamentoResponse(decimal ValorObservado, decimal Limite, string Unidade, decimal ValorCalculado, string RegraAplicada,
    int VersaoProduto, string Moeda = "AOA");

public record PagamentoDetalheResponse(Guid Id, string? Referencia, RefResponse Agricultor, string Provincia, Guid ApoliceId, string? ApoliceReferencia,
    Guid EventoId, string? EventoReferencia, decimal Valor, EstadoPagamentoIndemnizacao Estado, string EstadoNome, CalculoPagamentoResponse Calculo,
    IReadOnlyList<EtapaResponse> Etapas, string CriadoPor, string? DecididoPor, string? AutorizadoPor, string? RejeitadoPor, string? MotivoRejeicao,
    string? MotivoExcepcao, bool SeparacaoFuncoesActiva, bool PodeAutorizar, string? MotivoNaoPodeAutorizar, DateTime CriadoEm, string Moeda = "AOA");

// ---------- A8 ----------

public record EventoListaItemResponse(Guid Id, string? Referencia, Guid ApoliceId, string? ApoliceReferencia, string ApoliceNumero, RefResponse Agricultor,
    string Provincia, ProdutoRefResponse? Produto, DateOnly JanelaInicio, DateOnly JanelaFim, decimal ChuvaMm, decimal NormalMm, int? Nivel,
    decimal ValorCalculado, EstadoEventoSinistro Estado, string EstadoNome, EstadoConsensoJanela? Consenso, DateTime CriadoEm, string Moeda = "AOA")
{
    public decimal? IndicePct { get; init; }
    public string? Campanha { get; init; }
    public TipoEventoIndice? Tipo { get; init; }
    public string? AlertaRiscoBase { get; init; }
    /// <summary>Primeiro motivo do estado (o que levou o caso ao Operador).</summary>
    public string? Motivo { get; init; }
}

public record SerieDiariaPontoResponse(DateOnly Data, decimal? Mm);

public record LimiteClimaResponse(decimal Valor, string Unidade, string Direccao, int JanelaDias);

public record FonteClimaResponse(string Codigo, string Nome, string Papel, string Resolucao);

public record ValorFonteResponse(string Fonte, string Papel, decimal? Mm);

// ---------- A10 ----------

public record ClimaApoliceResponse(Guid ApoliceId, IReadOnlyList<SerieDiariaPontoResponse> Serie, LimiteClimaResponse? Limite, decimal? Acumulado,
    int DiasComDados, int DiasJanela, FonteClimaResponse? Fonte, DateTime? UltimaActualizacao, string? Aviso)
{
    /// <summary>Estação onde se lê a chuva desta apólice; nulo numa célula de satélite.</summary>
    public string? EstacaoNome { get; init; }
    /// <summary>Estação virtual (série estimada, não medida).</summary>
    public bool EstacaoVirtual { get; init; }
}

public record ProximaAccaoResponse(string Tipo, string Titulo, string Descricao, string Accao);

public record ApoliceInicioResponse(Guid Id, string? Referencia, string Numero, EstadoCoberturaApolice EstadoCobertura, string EstadoCoberturaNome,
    decimal Capital, VigenciaResponse Vigencia, string Moeda = "AOA");

public record IndemnizacaoInicioResponse(decimal Valor, string Estado, string EstadoNome, string? PagamentoReferencia, string Moeda = "AOA");

public record ChuvaInicioResponse(decimal? AcumuladoMm, int DiasComDados, int DiasJanela, FonteClimaResponse? Fonte, string? Aviso);

public record InicioAgricultorResponse(string Saudacao, RefResponse? Fazenda, string? Campanha, ApoliceInicioResponse? Apolice,
    ProximaAccaoResponse? ProximaAccao, ChuvaInicioResponse? Chuva30Dias, IndemnizacaoInicioResponse? Indemnizacao,
    IReadOnlyList<SerieDiariaPontoResponse> Serie, int NotificacoesPorLer, DateTime GeradoEm);

public record MissaoInspectorResumoResponse(Guid Id, string? Referencia, TipoMissao Tipo, EstadoMissao Estado, string? ParcelaNome, string? FazendaNome,
    string? Provincia, DateOnly DataLimite, DateTime? DataProposta, EstadoVisita? EstadoVisita, bool Prioritaria, string? Objectivo = null);

public record TarefaInspectorResponse(Guid MissaoId, string? Referencia, string Tarefa, DateOnly? Prazo, string? FazendaNome = null,
    DateTime? DataVisita = null);

public record InspectorInicioResponse(int MissoesAtribuidas, IReadOnlyList<MissaoInspectorResumoResponse> Atribuidas,
    IReadOnlyList<MissaoInspectorResumoResponse> Prioritarias, int VisitasAgendadas, MissaoInspectorResumoResponse? ProximaVisita,
    int RascunhosPorEnviar, IReadOnlyList<TarefaInspectorResponse> ProximasTarefas, DateTime GeradoEm);

// ---------- A11 ----------

public record FonteAtrasadaResponse(string Codigo, string Nome, double AtrasoHoras);

public record FontesActivasResponse(int Activas, int Total, IReadOnlyList<FonteAtrasadaResponse> Atrasadas);

public record QualidadeProvinciaResponse(string Codigo, string Nome, decimal? Pct, decimal LimiarMinimoPct, bool AbaixoDoLimiar);
