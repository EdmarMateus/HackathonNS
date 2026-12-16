using CadeLabs.Application.Extensions;
using CadeLabs.Application.Interfaces;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.Calculators;

/// <summary>Mínimos da cobertura, lidos de ParametroActuarial (nunca valores por omissão).</summary>
/// <param name="AceitaSoGrelha">COBERTURA_ACEITA_SO_GRELHA = 1: só grelha também vende (sem exigir estação no raio).</param>
public record MinimosCobertura(decimal AnosSerieMin, decimal CompletudeMinPct, decimal RaioKm, decimal SuspeitosMaxPct, EstadoCobertura MinimoVenda,
    bool AceitaSoGrelha = false)
{
    /// <summary>Mínimo efectivo: com AceitaSoGrelha, SoGrelha basta.</summary>
    public EstadoCobertura MinimoEfectivo => AceitaSoGrelha && MinimoVenda > EstadoCobertura.SoGrelha ? EstadoCobertura.SoGrelha : MinimoVenda;
}

/// <summary>Uma estação da zona, com a série resumida e se conta para o estado (e porquê não).</summary>
public record EstacaoAvaliada(
    LocalObservacao Local,
    SerieEstacao? Serie,
    decimal AnosDeSerie,
    decimal CompletudePct,
    decimal SuspeitosPct,
    bool Conta,
    IReadOnlyList<string> Motivos,
    string? AlertaQualidade);

/// <summary>Estado calculado de uma zona, com o porquê, o que falta para subir e os alertas de qualidade.</summary>
public record AvaliacaoZona(
    EstadoCobertura Estado,
    IReadOnlyList<EstacaoAvaliada> Estacoes,
    int Celulas,
    IReadOnlyList<string> Porque,
    IReadOnlyList<string> OQueFalta,
    IReadOnlyList<string> Alertas)
{
    public IEnumerable<EstacaoAvaliada> QueContam => Estacoes.Where(e => e.Conta);
}

/// <summary>Resultado da verificação de venda numa zona. Codigo nulo quando cumpre.</summary>
public record VerificacaoCobertura(
    bool Cumpre,
    string? Codigo,
    string Mensagem,
    IReadOnlyList<string> OQueFalta,
    EstadoCobertura Estado,
    EstadoCobertura Minimo,
    double? DistanciaKm)
{
    /// <summary>Avisos que não bloqueiam (limite anterior a 2024, província sem polígono próprio): a política final é da NOSSA.</summary>
    public IReadOnlyList<string> Avisos { get; init; } = [];
}

/// <summary>
/// Estado de cobertura por zona (funções puras). SemDados: nem estação que conte nem célula de grelha. SoGrelha: só células.
/// EstacaoParcial: pelo menos uma estação Validada com anos de série e completude nos mínimos. Calibrada: além disso, a região
/// tem calibração e margem de erro Homologadas (hoje nenhuma, TODO(P11b)). Suspensa ou muitos Suspeito: alerta, não muda o estado.
/// </summary>
public static class CoberturaCalculator
{
    public const string ZonaSemCobertura = "ZONA_SEM_COBERTURA";
    public const string ZonaSoGrelha = "ZONA_SO_GRELHA";
    public const string EstacaoForaDoRaio = "ESTACAO_FORA_DO_RAIO";

    /// <summary>Token de cor para o front (sem cores no backend).</summary>
    public static string CorToken(EstadoCobertura e) => e switch
    {
        EstadoCobertura.SoGrelha => "so_grelha",
        EstadoCobertura.EstacaoParcial => "parcial",
        EstadoCobertura.Calibrada => "calibrada",
        _ => "sem_dados"
    };

    public static EstacaoAvaliada AvaliarEstacao(LocalObservacao l, SerieEstacao? s, MinimosCobertura m)
    {
        var diasPeriodo = s is null ? 0 : s.Ultima.DayNumber - s.Primeira.DayNumber + 1;
        var anos = diasPeriodo == 0 ? 0m : Math.Round(diasPeriodo / 365.25m, 1, MidpointRounding.AwayFromZero);
        var completude = diasPeriodo == 0 ? 0m : Math.Round(s!.DiasComValor * 100m / diasPeriodo, 1, MidpointRounding.AwayFromZero);
        var suspeitos = s is null || s.Observacoes == 0 ? 0m : Math.Round(s.Suspeitos * 100m / s.Observacoes, 1, MidpointRounding.AwayFromZero);

        var motivos = new List<string>();
        if (l.Estado != EstadoLocalObservacao.Validado)
            motivos.Add($"Está {l.Estado.GetDescription().ToLowerInvariant()}: só contam estações validadas.");
        if (s is null)
            motivos.Add("Ainda não tem série de chuva diária.");
        else
        {
            if (anos < m.AnosSerieMin)
                motivos.Add($"Série de {anos:0.#} anos ({s.Primeira:yyyy-MM-dd} a {s.Ultima:yyyy-MM-dd}); o mínimo é {m.AnosSerieMin:0.#}.");
            if (completude < m.CompletudeMinPct)
                motivos.Add($"Completude de {completude:0.#} %; o mínimo é {m.CompletudeMinPct:0.#} %.");
        }

        string? alerta = null;
        if (l.Estado == EstadoLocalObservacao.Suspensa)
            alerta = $"Estação {l.Codigo} suspensa{(string.IsNullOrWhiteSpace(l.MotivoEstado) ? "" : $" ({l.MotivoEstado})")}: não deve decidir pagamentos.";
        else if (suspeitos > m.SuspeitosMaxPct)
            alerta = $"Estação {l.Codigo} com {suspeitos:0.#} % de valores suspeitos (máximo {m.SuspeitosMaxPct:0.#} %): rever a série.";

        return new EstacaoAvaliada(l, s, anos, completude, suspeitos, motivos.Count == 0, motivos, alerta);
    }

    public static AvaliacaoZona AvaliarZona(string nome, IReadOnlyList<EstacaoAvaliada> estacoes, int celulas, bool regiaoCalibrada, MinimosCobertura m)
    {
        var contam = estacoes.Where(e => e.Conta).ToList();
        var estado = contam.Count > 0
            ? regiaoCalibrada ? EstadoCobertura.Calibrada : EstadoCobertura.EstacaoParcial
            : celulas > 0 ? EstadoCobertura.SoGrelha : EstadoCobertura.SemDados;

        var porque = new List<string>();
        if (contam.Count > 0)
            porque.Add($"{contam.Count} estação(ões) validada(s) com série suficiente: " +
                       string.Join(", ", contam.Select(e => $"{e.Local.Codigo} ({e.AnosDeSerie:0.#} anos, {e.CompletudePct:0.#} %)")) + ".");
        else if (estacoes.Count > 0)
            porque.Add($"{estacoes.Count} estação(ões) na província, mas nenhuma cumpre os mínimos ({m.AnosSerieMin:0.#} anos de série, " +
                       $"{m.CompletudeMinPct:0.#} % de completude, validada).");
        else
            porque.Add($"Não há estações declaradas em {nome}.");
        porque.Add(celulas > 0
            ? $"{celulas} célula(s) da grelha de satélite CHIRPS (resultado Preliminar)."
            : "Sem células da grelha de satélite.");
        if (estado == EstadoCobertura.Calibrada)
            porque.Add("A região tem calibração e margem de erro Homologadas.");

        var falta = new List<string>();
        switch (estado)
        {
            case EstadoCobertura.SemDados:
                falta.Add("Ligar a grelha de satélite a esta província (passa a Só grelha), ou importar e validar uma estação com série.");
                break;
            case EstadoCobertura.SoGrelha:
                falta.Add($"Validar uma estação na província com pelo menos {m.AnosSerieMin:0.#} anos de série e {m.CompletudeMinPct:0.#} % de completude.");
                falta.AddRange(estacoes.Where(e => !e.Conta).Select(e => $"{e.Local.Codigo}: {string.Join(" ", e.Motivos)}"));
                break;
            case EstadoCobertura.EstacaoParcial:
                falta.Add("Homologar a calibração e a margem de erro de uma fonte na região desta província (TODO(P11b): hoje nenhuma).");
                break;
        }

        var alertas = estacoes.Where(e => e.AlertaQualidade is not null).Select(e => e.AlertaQualidade!).ToList();
        return new AvaliacaoZona(estado, estacoes, celulas, porque, falta, alertas);
    }

    /// <summary>
    /// Pode vender-se na zona? Estado abaixo do mínimo: ZONA_SEM_COBERTURA (ou ZONA_SO_GRELHA se só há grelha e o mínimo pede estação).
    /// Mínimo com estação e a estação que conta mais próxima longe de mais: ESTACAO_FORA_DO_RAIO.
    /// </summary>
    public static VerificacaoCobertura Verificar(string nome, AvaliacaoZona z, MinimosCobertura m, (string Codigo, double Km)? maisProxima)
    {
        var minimo = m.MinimoEfectivo;
        if (z.Estado < minimo)
        {
            var codigo = z.Estado == EstadoCobertura.SoGrelha && minimo >= EstadoCobertura.EstacaoParcial ? ZonaSoGrelha : ZonaSemCobertura;
            var msg = codigo == ZonaSoGrelha
                ? $"Ainda não vendemos em {nome}: só temos dados de satélite e é preciso pelo menos uma estação com série validada."
                : $"Ainda não vendemos em {nome}: a cobertura de dados é \"{z.Estado.GetDescription()}\" e o produto pede \"{minimo.GetDescription()}\".";
            return new VerificacaoCobertura(false, codigo, msg, z.OQueFalta, z.Estado, minimo, maisProxima?.Km);
        }
        if (minimo >= EstadoCobertura.EstacaoParcial && z.Estado >= EstadoCobertura.EstacaoParcial && (maisProxima is null || (decimal)maisProxima.Value.Km > m.RaioKm))
        {
            var msg = maisProxima is { } p
                ? $"A estação com série mais próxima ({p.Codigo}) fica a {p.Km:0.#} km da lavra; o máximo é {m.RaioKm:0.#} km."
                : "Não há nenhuma estação com série validada para medir a chuva desta lavra.";
            return new VerificacaoCobertura(false, EstacaoForaDoRaio, msg,
                [$"Uma estação validada com série a menos de {m.RaioKm:0.#} km da lavra (ou confirmar as coordenadas da lavra)."],
                z.Estado, minimo, maisProxima?.Km);
        }
        return new VerificacaoCobertura(true, null, $"Cobertura em {nome}: {z.Estado.GetDescription()}.", [], z.Estado, minimo, maisProxima?.Km);
    }
}
