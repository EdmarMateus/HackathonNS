namespace CadeLabs.Application.Auditoria;

/// <summary>Nomes estáveis das acções e entidades auditadas (filtráveis em GET /auditoria).</summary>
public static class AccoesAuditoria
{
    public const string CriarApolice = "CriarApolice";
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
    public const string AlterarEstadoFonte = "AlterarEstadoFonte";
    public const string AlterarPapelAtribuicao = "AlterarPapelAtribuicao";
    public const string CriarLocalObservacao = "CriarLocalObservacao";
}

public static class EntidadesAuditoria
{
    public const string Apolice = "Apolice";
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
}
