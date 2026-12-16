using System.ComponentModel;

namespace CadeLabs.Domain.Enums;

/// <summary>Estados da proposta de seguro (P4). Emitida, Recusada e Expirada são finais.</summary>
public enum EstadoProposta
{
    [Description("Cotada")] Cotada = 1,
    [Description("Condições aceites")] Aceite = 2,
    [Description("Prémio pendente")] PremioPendente = 3,
    [Description("Pronta a emitir")] ProntaAEmitir = 4,
    [Description("Emitida")] Emitida = 5,
    [Description("Recusada")] Recusada = 6,
    [Description("Expirada")] Expirada = 7
}

/// <summary>Estado do pagamento do prémio (simulado até haver integração de pagamentos).</summary>
public enum EstadoPagamentoPremio
{
    [Description("Pendente")] Pendente = 1,
    [Description("Confirmado")] Confirmado = 2,
    [Description("Falhado")] Falhado = 3
}

/// <summary>Estado de um evento de sinistro (P6). Suspenso não gera ordem de pagamento.</summary>
public enum EstadoEventoSinistro
{
    [Description("Em avaliação")] Avaliacao = 1,
    [Description("Confirmado")] Confirmado = 2,
    [Description("Em revisão")] EmRevisao = 3,
    [Description("Aprovado")] Aprovado = 4,
    [Description("Rejeitado")] Rejeitado = 5,
    [Description("Pago")] Pago = 6,
    [Description("Suspenso")] Suspenso = 7
}

/// <summary>Estado do consenso das fontes para a janela.</summary>
public enum EstadoConsensoJanela
{
    [Description("Concordante")] Concordante = 1,
    [Description("Divergente")] Divergente = 2,
    [Description("Preliminar")] Preliminar = 3
}
