namespace CadeLabs.Application.Auditoria;

/// <summary>Nomes estáveis das acções e entidades auditadas (filtráveis em GET /auditoria).</summary>
public static class AccoesAuditoria
{
    // P4 (noite): subscrição
    public const string ArquivarModeloAnterior = "ArquivarModeloAnterior";
    public const string CriarProposta = "CriarProposta";
    public const string AceitarCondicoes = "AceitarCondicoes";
    public const string PedirPagamentoPremio = "PedirPagamentoPremio";
    public const string ConfirmarPagamentoPremio = "ConfirmarPagamentoPremio";
    public const string EmitirApolice = "EmitirApolice";
    public const string ExpirarProposta = "ExpirarProposta";
    public const string RecusarProposta = "RecusarProposta";
    public const string AtribuirVistoriaProposta = "AtribuirVistoriaProposta";
    public const string AprovarVistoriaProposta = "AprovarVistoriaProposta";
    // P6 (noite): sinistro
    public const string GerarEventoSinistro = "GerarEventoSinistro";
    public const string EventoDuplicado = "EventoDuplicado";
    public const string ValidarContaPagamento = "ValidarContaPagamento";
    public const string QuarentenaChuva = "QuarentenaChuva";
    public const string DecidirEventoSinistro = "DecidirEventoSinistro";
    public const string PagarEventoSinistro = "PagarEventoSinistro";
    public const string CriarApolice = "CriarApolice";
    public const string RegistarEndosso = "RegistarEndosso";
    public const string RecusarApolice = "RecusarApolice";
    public const string PagarPremioSimulado = "PagarPremioSimulado";
    public const string PublicarVersaoProduto = "PublicarVersaoProduto";
    public const string CriarCaso = "CriarCaso";
    public const string MensagemCaso = "MensagemCaso";
    public const string DecisaoCaso = "DecisaoCaso";
    public const string CalcularIndemnizacao = "CalcularIndemnizacao";
    public const string AutorizarIndemnizacao = "AutorizarIndemnizacao";
    public const string SuspenderIndemnizacao = "SuspenderIndemnizacao";
    public const string RetomarIndemnizacao = "RetomarIndemnizacao";
    public const string ConfirmarPagamentoSimulado = "ConfirmarPagamentoSimulado";
    public const string ReprocessarAvaliacao = "ReprocessarAvaliacao";
    public const string CenarioDemo = "CenarioDemo";
    public const string RemoverDemo = "RemoverDemo";
    public const string PrioridadeCaso = "PrioridadeCaso";
    public const string ImportarEstacoes = "ImportarEstacoes";
    public const string DefinirCulturasParcela = "DefinirCulturasParcela";
    public const string CriarMissao = "CriarMissao";
    public const string AceitarMissao = "AceitarMissao";
    public const string EnviarRelatorio = "EnviarRelatorio";
    public const string RevisaoRelatorio = "RevisaoRelatorio";
    public const string ImportarObservacoes = "ImportarObservacoes";
    // Fecho dos dados.
    public const string ConflitoObservacaoQuarentena = "ConflitoObservacaoQuarentena";
    public const string ResolverConflitoObservacao = "ResolverConflitoObservacao";
    public const string AvaliarQualidade = "AvaliarQualidade";
    public const string AlertaDadosGestor = "AlertaDadosGestor";
    public const string ReceberIndiceVegetacao = "ReceberIndiceVegetacao";
    public const string ReceberAreaAgricola = "ReceberAreaAgricola";
    public const string ExecutarBacktest = "ExecutarBacktest";
    public const string ExecutarCalibracao = "ExecutarCalibracao";
    public const string ProporParametrosCalibracao = "ProporParametrosCalibracao";
    public const string ImportarChirps = "ImportarChirps";
    public const string AlterarEstadoFonte = "AlterarEstadoFonte";
    public const string AlterarPapelAtribuicao = "AlterarPapelAtribuicao";
    public const string CriarLocalObservacao = "CriarLocalObservacao";
    /// <summary>Avaliação multi-fonte com leituras escritas à mão (nunca gera evento).</summary>
    public const string SimularLeiturasManuais = "SimularLeiturasManuais";
    public const string ConfirmarLocalObservacao = "ConfirmarLocalObservacao";
    public const string CriarFonte = "CriarFonte";
    public const string CriarAtribuicaoFonte = "CriarAtribuicaoFonte";
    public const string ReceberLote = "ReceberLote";
    public const string InspeccionarLote = "InspeccionarLote";
    public const string ValidarLote = "ValidarLote";
    public const string AceitarLote = "AceitarLote";
    public const string ReverterLote = "ReverterLote";
    public const string RejeitarLote = "RejeitarLote";
    public const string PreverFicheiroDados = "PreverFicheiroDados";
    public const string ValidarEstacaoFicheiro = "ValidarEstacaoFicheiro";
    public const string CriarMapeamento = "CriarMapeamento";
    public const string ReceberPacote = "ReceberPacote";
    public const string ValidarPacote = "ValidarPacote";
    public const string AceitarPacote = "AceitarPacote";
    public const string MarcarZerosSuspeitos = "MarcarZerosSuspeitos";
    public const string CalcularMargemFonte = "CalcularMargemFonte";
    public const string AlterarParametroActuarial = "AlterarParametroActuarial";
    public const string ImportarParametrosActuariais = "ImportarParametrosActuariais";
    public const string ReceberCamadaGeografica = "ReceberCamadaGeografica";
    public const string ReceberFicheiro = "ReceberFicheiro";
    public const string AlterarUsoFicheiro = "AlterarUsoFicheiro";
    public const string ExportarObservacoes = "ExportarObservacoes";
    public const string ImportarObservacoesMassa = "ImportarObservacoesMassa";
    public const string CancelarTrabalho = "CancelarTrabalho";
    // Painéis, referências e campo (A6–B6).
    public const string CriarPagamentoIndemnizacao = "CriarPagamentoIndemnizacao";
    public const string AutorizarPagamentoIndemnizacao = "AutorizarPagamentoIndemnizacao";
    public const string RejeitarPagamentoIndemnizacao = "RejeitarPagamentoIndemnizacao";
    public const string EnviarPagamentoIndemnizacao = "EnviarPagamentoIndemnizacao";
    public const string ReceberPagamentoIndemnizacao = "ReceberPagamentoIndemnizacao";
    public const string SeparacaoFuncoesRecusada = "SeparacaoFuncoesRecusada";
    public const string EditarCaso = "EditarCaso";
    public const string SubmeterCaso = "SubmeterCaso";
    public const string TriarCaso = "TriarCaso";
    public const string AtribuirMissaoCaso = "AtribuirMissaoCaso";
    public const string ProporVisita = "ProporVisita";
    public const string ResponderVisita = "ResponderVisita";
    public const string PrepararVisita = "PrepararVisita";
    public const string CheckInVisita = "CheckInVisita";
    public const string RegistarImpedimento = "RegistarImpedimento";
    public const string CarregarAnexo = "CarregarAnexo";
    public const string RemoverAnexo = "RemoverAnexo";
    public const string GuardarRelatorio = "GuardarRelatorio";
    public const string EnviarRelatorioV2 = "EnviarRelatorioV2";
    public const string ReverRelatorio = "ReverRelatorio";
    public const string RevelarContacto = "RevelarContacto";
    public const string SincronizarLote = "SincronizarLote";
}

public static class EntidadesAuditoria
{
    public const string Apolice = "Apolice";
    public const string Proposta = "Proposta";
    public const string EventoSinistro = "EventoSinistro";
    public const string PagamentoPremio = "PagamentoPremio";
    public const string Produto = "Produto";
    public const string Caso = "Caso";
    public const string Indemnizacao = "Indemnizacao";
    public const string Demo = "Demo";
    public const string Missao = "Missao";
    public const string Estacao = "Estacao";
    public const string Parcela = "Parcela";
    public const string Observacao = "Observacao";
    public const string FonteDados = "FonteDados";
    public const string AtribuicaoFonte = "AtribuicaoFonte";
    public const string LocalObservacao = "LocalObservacao";
    public const string LoteImportacao = "LoteImportacao";
    public const string MapeamentoFonte = "MapeamentoFonte";
    public const string LotePacote = "LotePacote";
    public const string MargemErroFonte = "MargemErroFonte";
    public const string ParametroActuarial = "ParametroActuarial";
    public const string CamadaGeografica = "CamadaGeografica";
    public const string FicheiroRecebido = "FicheiroRecebido";
    public const string Trabalho = "TrabalhoSegundoPlano";
    public const string PagamentoIndemnizacao = "PagamentoIndemnizacao";
    public const string Anexo = "Anexo";
    public const string Agricultor = "Agricultor";
}
