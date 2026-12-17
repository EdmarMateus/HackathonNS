using System.ComponentModel;

namespace CadeLabs.Domain.Enums;

public enum TipoNotificacao
{
    [Description("Apólice activa")] ApoliceActiva = 1,
    [Description("Apólice recusada")] ApoliceRecusada = 2,
    [Description("Alerta de chuva")] AlertaChuva = 3,
    [Description("Indemnização")] Indemnizacao = 4,
    [Description("Sem indemnização")] SemIndemnizacao = 5,
    [Description("Alerta de seca")] AlertaSeca = 6,
    [Description("Processo")] Caso = 7,
    [Description("Visita ao campo")] Visita = 8
}
