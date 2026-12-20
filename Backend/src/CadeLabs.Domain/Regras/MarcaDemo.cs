namespace CadeLabs.Domain.Regras;

/// <summary>
/// Marca dos dados do modo demonstração. Está no próprio identificador (DEMO-2026-AB12CD, PROP-DEMO-…), por isso vai com o registo para
/// todos os ecrãs; a chuva injectada tem a fonte DEMO e a origem "demo", que as leituras normais nunca vêem.
/// </summary>
public static class MarcaDemo
{
    public const string Fonte = "DEMO";
    public const string Apolice = "DEMO-";
    public const string Proposta = "PROP-DEMO-";
    /// <summary>Começo do título das notificações de uma apólice DEMO.</summary>
    public const string Aviso = "[DEMO]";
    /// <summary>Começo da referência dos eventos decididos com a chuva injectada, também quando a apólice é real.</summary>
    public const string Evento = "EVT-DEMO-";
    /// <summary>Começo do nome do agricultor dos casos preparados: aparecem nas listas, mas não contam nos totais da Visão geral.</summary>
    public const string AgricultorCaso = "[DEMO] Fluxo ";
    public const string OrigemObservacao = "demo";

    public static bool EhApolice(string? numero) => numero?.StartsWith(Apolice, StringComparison.Ordinal) == true;
    public static bool EhProposta(string? referencia) => referencia?.StartsWith(Proposta, StringComparison.Ordinal) == true;
    public static bool EhEvento(string? referencia) => referencia?.StartsWith(Evento, StringComparison.Ordinal) == true;
    public static string NovoCodigo() => Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();
}
