using System.ComponentModel;

namespace CadeLabs.Domain.Enums;

/// <summary>
/// Estado de qualidade de uma observação (fecho dos dados, D3). O valor original nunca muda: só o estado.
/// Rejeitada nunca entra em cálculos; Suspeita só entra se o Gestor o permitir (QUALIDADE_PENTADAS_ACEITA_SUSPEITA).
/// </summary>
public enum EstadoQualidadeObservacao
{
    [Description("Válida")] Valida = 1,
    [Description("Suspeita")] Suspeita = 2,
    [Description("Rejeitada")] Rejeitada = 3
}

/// <summary>Saúde dos dados de uma estação ou fonte: completude e frescura contra os limiares (DADOS_*, FRESCURA_*, QUALIDADE_*).</summary>
public enum SaudeDados
{
    [Description("Saudável")] Saudavel = 1,
    [Description("Degradada")] Degradada = 2,
    [Description("Crítica")] Critica = 3,
    [Description("Sem dados")] SemDados = 4
}

/// <summary>Dois valores diferentes para a mesma estação e data: fica em quarentena até o Gestor escolher.</summary>
public enum EstadoConflitoObservacao
{
    [Description("Pendente")] Pendente = 1,
    [Description("Ficou o valor gravado")] FicouGravado = 2,
    [Description("Ficou o valor novo")] FicouNovo = 3,
    [Description("Ambos rejeitados")] Rejeitado = 4
}
