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
    [Description("Concluído")] Concluido = 5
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
