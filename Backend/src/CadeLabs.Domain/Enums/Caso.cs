using System.ComponentModel;

namespace CadeLabs.Domain.Enums;

public enum TipoCaso
{
    [Description("Dados insuficientes")] DadosInsuficientes = 1,
    [Description("Indemnização acima do limite")] IndemnizacaoAcimaDoLimite = 2,
    [Description("Reclamação")] Reclamacao = 3,
    [Description("Outro")] Outro = 4
}

public enum EstadoCaso
{
    [Description("Aberto")] Aberto = 1,
    [Description("Em análise")] EmAnalise = 2,
    [Description("A aguardar informação")] AguardaInformacao = 3,
    [Description("Decidido")] Decidido = 4,
    [Description("Concluído")] Concluido = 5,
    /// <summary>A9: guardado pelo agricultor, ainda não submetido (invisível ao staff).</summary>
    [Description("Rascunho")] Rascunho = 6
}

public enum PrioridadeCaso
{
    [Description("Baixa")] Baixa = 1,
    [Description("Normal")] Normal = 2,
    [Description("Alta")] Alta = 3
}

public enum OrigemCaso
{
    [Description("Sistema")] Sistema = 1,
    [Description("Agricultor")] Agricultor = 2,
    [Description("Funcionário NOSSA")] Funcionario = 3
}

public enum TipoEventoCaso
{
    [Description("Criação")] Criacao = 1,
    [Description("Mensagem")] Mensagem = 2,
    [Description("Decisão")] Decisao = 3,
    [Description("Sistema")] Sistema = 4
}

public enum TipoDecisaoCaso
{
    [Description("Autorizar pagamento")] AutorizarPagamento = 1,
    [Description("Suspender pagamento")] SuspenderPagamento = 2,
    [Description("Retomar pagamento")] RetomarPagamento = 3,
    [Description("Reprocessar avaliação")] ReprocessarAvaliacao = 4,
    [Description("Pedir informação ao agricultor")] PedirInformacao = 5,
    [Description("Encerrar caso")] Encerrar = 6
}

/// <summary>A9: catálogo de assuntos de um pedido do agricultor (assuntoCaso em /catalogos).</summary>
public enum AssuntoCaso
{
    [Description("Seca ou falta de chuva")] Seca = 1,
    [Description("Excesso de chuva ou inundação")] ExcessoChuva = 2,
    [Description("Pragas ou doenças")] Pragas = 3,
    [Description("Dúvida sobre o pagamento")] Pagamento = 4,
    [Description("Dúvida sobre a apólice")] Apolice = 5,
    [Description("Dados da fazenda ou da parcela")] DadosFazenda = 6,
    [Description("Reclamação")] Reclamacao = 7,
    [Description("Outro assunto")] Outro = 8
}

/// <summary>A3: prioridade de um item da fila de trabalho.</summary>
public enum PrioridadeFila
{
    [Description("Alta")] Alta = 1,
    [Description("Média")] Media = 2,
    [Description("Normal")] Normal = 3
}
