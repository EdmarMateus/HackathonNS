namespace CadeLabs.Application.Configuracao;

/// <summary>Secção "Qualidade" (fecho dos dados, D3). Valores por omissão documentados em docs/dados/FONTES-DADOS.md.</summary>
public class OpcoesQualidade
{
    /// <summary>Meses da época das chuvas usados quando a região não tem lista própria (Novembro a Março, como nos pacotes).</summary>
    public int[] MesesChuvososPorOmissao { get; set; } = [11, 12, 1, 2, 3];
    /// <summary>Fonte de grelha mostrada ao lado das lacunas de uma estação (só informação, nunca preenche). Configurável.</summary>
    public string FonteReferenciaLacunas { get; set; } = "CHIRPS";
    /// <summary>Meses da época das chuvas por região climática (R1…R7). [A CONFIRMAR] com o INAMET.</summary>
    public Dictionary<string, int[]> MesesChuvososPorRegiao { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>Máximo de conflitos listados por pedido.</summary>
    public int LimiteConflitos { get; set; } = 200;

    public IReadOnlySet<int> MesesChuvosos(string? regiao) =>
        (regiao is not null && MesesChuvososPorRegiao.TryGetValue(regiao, out var m) ? m : MesesChuvososPorOmissao).ToHashSet();
}

/// <summary>
/// Secção "FontesExternas" (fecho dos dados, D7). Chamadas HTTP só aos hosts fixos no código; sem chave a fonte fica desactivada.
/// </summary>
public class OpcoesFontesExternas
{
    /// <summary>Worker de actualização do ERA5 (Open-Meteo). Desligado em Testing, sempre.</summary>
    public bool Era5Activo { get; set; } = true;
    /// <summary>Intervalo entre ciclos do worker.</summary>
    public int Era5IntervaloMinutos { get; set; } = 360;
    /// <summary>Pedidos HTTP no máximo por ciclo (um por ponto).</summary>
    public int Era5MaxPedidosPorCiclo { get; set; } = 40;
    /// <summary>Dias para trás pedidos em cada ciclo (o ERA5 tem cerca de 5 dias de atraso).</summary>
    public int Era5DiasParaTras { get; set; } = 60;
    /// <summary>Tempo limite de cada pedido.</summary>
    public int TimeoutSegundos { get; set; } = 20;
    /// <summary>Tentativas por pedido (com espera crescente: 1 s, 2 s, 4 s…).</summary>
    public int Tentativas { get; set; } = 3;
    /// <summary>Validade da cache das respostas, em minutos.</summary>
    public int CacheMinutos { get; set; } = 180;
    /// <summary>
    /// Chave opcional do Climate Data Store do Copernicus (ligação directa, não implementada). Nunca obrigatória e nunca no código:
    /// vem de variável de ambiente ou user-secrets. Sem ela, a ligação directa fica desactivada.
    /// </summary>
    public string? CopernicusCdsChave { get; set; }
}
