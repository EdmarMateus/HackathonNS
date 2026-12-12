using CadeLabs.Domain.Enums;

namespace CadeLabs.Domain.Regras;

/// <summary>
/// Máquina de estados da indemnização. O valor calculado nunca muda por decisão humana; só o estado.
///   0 AOA                → SemDireito
///   ≤ limite do produto  → Autorizada (regra automática)
///   &gt; limite do produto  → AguardaAutorizacao (um funcionário autoriza)
///   AguardaAutorizacao/Calculada → Autorizada (autorizar)
///   AguardaAutorizacao/Calculada/Autorizada → Suspensa (suspender, com motivo)
///   Suspensa → Autorizada (se já tinha sido autorizada) ou AguardaAutorizacao (retomar)
///   Autorizada → PagaSimulada (confirmar pagamento simulado)
/// </summary>
public static class RegrasIndemnizacao
{
    public static EstadoIndemnizacao EstadoInicial(decimal valor, decimal limiteAutorizacaoAutomatica) =>
        valor <= 0 ? EstadoIndemnizacao.SemDireito
        : valor > limiteAutorizacaoAutomatica ? EstadoIndemnizacao.AguardaAutorizacao
        : EstadoIndemnizacao.Autorizada;

    public static bool PodeAutorizar(EstadoIndemnizacao e) =>
        e is EstadoIndemnizacao.AguardaAutorizacao or EstadoIndemnizacao.Calculada;

    public static bool PodeSuspender(EstadoIndemnizacao e) =>
        e is EstadoIndemnizacao.AguardaAutorizacao or EstadoIndemnizacao.Calculada or EstadoIndemnizacao.Autorizada;

    public static bool PodeRetomar(EstadoIndemnizacao e) => e == EstadoIndemnizacao.Suspensa;

    public static bool PodeConfirmarPagamento(EstadoIndemnizacao e) => e == EstadoIndemnizacao.Autorizada;

    /// <summary>Ao retomar, volta a Autorizada se alguém já a tinha autorizado; senão volta a aguardar autorização.</summary>
    public static EstadoIndemnizacao EstadoAoRetomar(DateTime? autorizadoEm) =>
        autorizadoEm is null ? EstadoIndemnizacao.AguardaAutorizacao : EstadoIndemnizacao.Autorizada;
}
