using System.ComponentModel;

namespace CadeLabs.Domain.Enums;

public enum TipoMissao
{
    [Description("Vistoria de parcela")] VistoriaDeParcela = 1,
    [Description("Verificação de evento")] VerificacaoDeEvento = 2,
    [Description("Outro")] Outro = 3
}

/// <summary>Atribuida → EmCurso → Concluida; Atribuida ou EmCurso → Cancelada. Outras transições: 409.</summary>
public enum EstadoMissao
{
    [Description("Atribuída")] Atribuida = 1,
    [Description("Em curso")] EmCurso = 2,
    [Description("Concluída")] Concluida = 3,
    [Description("Cancelada")] Cancelada = 4
}

/// <summary>B1: estado da proposta de visita ao agricultor.</summary>
public enum EstadoVisita
{
    [Description("Proposta")] Proposta = 1,
    [Description("Confirmada")] Confirmada = 2,
    [Description("Reagendada")] Reagendada = 3,
    [Description("Recusada")] Recusada = 4
}

/// <summary>Porque a visita não se pôde fazer; a missão continua e o Inspector propõe outra data.</summary>
public enum TipoImpedimento
{
    [Description("Agricultor ausente")] Ausencia = 1,
    [Description("Sem acesso ao local")] Acesso = 2,
    [Description("Condições de segurança")] Seguranca = 3,
    [Description("Outro motivo")] Outro = 4
}

/// <summary>B1: passos da missão no ecrã do Inspector.</summary>
public enum PassoMissao
{
    [Description("Detalhe da missão")] DetalheMissao = 1,
    [Description("Preparação da visita")] PreparacaoVisita = 2,
    [Description("Visita ao campo")] VisitaCampo = 3,
    [Description("Evidências")] Evidencias = 4,
    [Description("Relatório")] Relatorio = 5,
    [Description("Complementos")] Complementos = 6
}

public enum EstadoPasso
{
    [Description("Por iniciar")] PorIniciar = 1,
    [Description("Em curso")] EmCurso = 2,
    [Description("Concluído")] Concluido = 3
}

/// <summary>B4: relatório v2 (com versões).</summary>
public enum EstadoRelatorioMissao
{
    [Description("Rascunho")] Rascunho = 1,
    [Description("Enviado")] Enviado = 2,
    [Description("Complemento pedido")] ComplementoPedido = 3,
    [Description("Aprovado")] Aprovado = 4
}

/// <summary>B3: a que recurso pertence um anexo.</summary>
public enum DonoAnexo
{
    [Description("Missão")] Missao = 1,
    [Description("Caso")] Caso = 2
}
