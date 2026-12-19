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
    [Description("Expirada")] Expirada = 7,
    /// <summary>De uma cultura ou de um modelo que já não existe (antes do Anexo A).</summary>
    [Description("Arquivada (modelo anterior)")] Arquivada = 8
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

/// <summary>A6: métodos de pagamento do prémio (simulados).</summary>
public enum MetodoPagamento
{
    [Description("Multicaixa Express")] MulticaixaExpress = 1,
    [Description("Referência bancária")] ReferenciaBancaria = 2
}

/// <summary>A6: estado da cobrança do prémio visto pelo staff (calculado: Expirada = pendente com a proposta expirada; Excepcao = falhado).</summary>
public enum EstadoCobranca
{
    [Description("Pendente")] Pendente = 1,
    [Description("Paga")] Paga = 2,
    [Description("Expirada")] Expirada = 3,
    [Description("Excepção")] Excepcao = 4
}

/// <summary>A5: estado de cobertura calculado no servidor (Activa só com prémio confirmado e vigência iniciada).</summary>
public enum EstadoCoberturaApolice
{
    [Description("Activa")] Activa = 1,
    [Description("A aguardar prémio")] AguardaPremio = 2,
    [Description("A aguardar início")] AguardaInicio = 3,
    [Description("Expirada")] Expirada = 4
}

/// <summary>A7: estado do pagamento de uma indemnização (PAY-…).</summary>
public enum EstadoPagamentoIndemnizacao
{
    [Description("A autorizar")] AAutorizar = 1,
    [Description("Reservada")] Reservada = 2,
    [Description("Enviada")] Enviada = 3,
    [Description("Recebida")] Recebida = 4,
    [Description("Rejeitada")] Rejeitada = 5,
    [Description("Excepção")] Excepcao = 6
}
