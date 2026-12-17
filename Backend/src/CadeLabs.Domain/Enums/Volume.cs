using System.ComponentModel;

namespace CadeLabs.Domain.Enums;

/// <summary>Ciclo de um trabalho em segundo plano. Pendente → EmCurso → Concluido | Falhou | Cancelado (com novas tentativas pelo meio).</summary>
public enum EstadoTrabalho
{
    [Description("Pendente")] Pendente = 1,
    [Description("Em curso")] EmCurso = 2,
    [Description("Concluído")] Concluido = 3,
    [Description("Falhou")] Falhou = 4,
    [Description("Cancelado")] Cancelado = 5
}

/// <summary>O que um trabalho faz. Cada tipo tem um executor registado.</summary>
public enum TipoTrabalho
{
    /// <summary>Importa um ficheiro canónico observacao_v1 em massa (COPY para staging, depois INSERT idempotente).</summary>
    [Description("Importar observações")] ImportarObservacoes = 1,
    /// <summary>Recalcula AcumuladoPentada a partir das observações diárias e das pêntadas publicadas.</summary>
    [Description("Recalcular pêntadas")] RecalcularPentadas = 2,
    /// <summary>Recalcula a climatologia (média e percentis por pêntada do ano) na janela da normal.</summary>
    [Description("Recalcular climatologia")] RecalcularClimatologia = 3,
    /// <summary>Inspecciona e valida cada ficheiro de um pacote (relatório por ficheiro e resumo do pacote).</summary>
    [Description("Validar pacote")] ValidarPacote = 4,
    /// <summary>Aceita os ficheiros validados de um pacote (os outros não bloqueiam) e pede o recálculo das pêntadas.</summary>
    [Description("Aceitar pacote")] AceitarPacote = 5,
    /// <summary>Aplica as regras de qualidade (QUALIDADE_*) às observações de uma fonte e/ou local e pede o recálculo dos derivados.</summary>
    [Description("Avaliar qualidade")] AvaliarQualidade = 6,
    /// <summary>Aplica a regra de um produto a cada ano histórico das séries válidas (frequências, perda esperada).</summary>
    [Description("Backtest")] Backtest = 7,
    /// <summary>Compara fontes com a referência por região (viés, RMSE, correlação, concordância) e propõe margens.</summary>
    [Description("Calibração")] Calibracao = 8
}

/// <summary>O que a licença de um ficheiro recebido permite. Restrito: usa-se nos cálculos, mas nunca sai em exportações.</summary>
public enum UsoPermitido
{
    [Description("Livre (pode exportar-se)")] Livre = 1,
    [Description("Restrito (não sai em exportações)")] Restrito = 2
}
