using System.ComponentModel;

namespace CadeLabs.Domain.Enums;

/// <summary>Vistoria presencial de uma proposta aceite, calculada da missão do Inspector. O prémio só se paga com ela Aprovada.</summary>
public enum EstadoVistoria
{
    [Description("À espera de inspector")] PorAtribuir = 1,
    [Description("Inspector atribuído, visita por marcar")] PorMarcar = 2,
    [Description("Data da visita proposta")] DataProposta = 3,
    [Description("Visita marcada")] Marcada = 4,
    [Description("Visita em curso")] EmCurso = 5,
    [Description("Relatório em análise")] EmAnalise = 6,
    [Description("Dados validados")] Aprovada = 7
}
