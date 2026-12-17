using System.Globalization;
using System.Text.Json;
using CadeLabs.Application.Calculators;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Parametros;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;

namespace CadeLabs.Application.Services;

/// <param name="ChuvaMm">Soma das pêntadas completas da fonte que decide (consenso), na janela.</param>
/// <param name="NormalMm">Soma, pêntada a pêntada, do percentil NORMAL_ESTATISTICA_PERCENTIL da climatologia NORMAL_PERIODO_ANO_INICIO–FIM.</param>
/// <param name="ConfirmacaoMm">Soma da fonte de confirmação se tiver todas as pêntadas; senão nulo.</param>
/// <param name="Evidencia">Linhas em texto: local, fontes, cada pêntada (chuva e normal).</param>
/// <param name="MotivoSuspensao">Fecho dos dados (D3): as fontes que decidiram estão Críticas → o evento fica Suspenso (sem ordem de pagamento).</param>
public record ChuvaJanela(decimal ChuvaMm, decimal NormalMm, decimal? ConfirmacaoMm, EstadoConsensoJanela Consenso, string Fonte,
    string LocalCodigo, IReadOnlyList<string> Evidencia, string? MotivoSuspensao = null);

public interface IChuvaJanelaService
{
    /// <summary>Chuva, normal e consenso da janela para a fonte da apólice. Sem dados completos: SEM_DADOS_NA_JANELA (não calcula).</summary>
    Task<ChuvaJanela> LerAsync(Apolice apolice, DateOnly inicio, DateOnly fim, CancellationToken ct);
}

/// <summary>
/// Lê a chuva de uma janela de evento (ponto 2 do fluxo real): local de observação da estação/célula da apólice (FonteChuvaService),
/// pêntadas pré-calculadas (AcumuladoPentada) da fonte que o ConsensoService escolhe em cada pêntada, normal da climatologia.
/// Nunca preenche falta com zero: uma pêntada incompleta ou sem climatologia pára o cálculo com SEM_DADOS_NA_JANELA.
/// </summary>
public class ChuvaJanelaService(
    IFonteChuvaService fonteChuva,
    IEstacaoMeteorologicaRepository estacoes,
    IConsensoService consenso,
    IRepositorioVolume volume,
    IFonteDadosRepository fontes,
    IParametroActuarialRepository parametros,
    IClock clock,
    IQualidadeDadosService? qualidade = null,
    IDadosQualidadeRepository? dadosQualidade = null) : IChuvaJanelaService
{
    public const string FonteCritica = "FONTE_CRITICA";
    public const string SemConfirmacaoSatelite = "SEM_CONFIRMACAO_SATELITE";
    public const string DadosSimulados = "DADOS_SIMULADOS";

    public const string SemDados = "SEM_DADOS_NA_JANELA";
    private const decimal Completa = 100m;

    public async Task<ChuvaJanela> LerAsync(Apolice apolice, DateOnly inicio, DateOnly fim, CancellationToken ct)
    {
        if (apolice.EstacaoId is not { } estacaoId)
            throw Falta("A apólice não tem estação nem célula de chuva ligada.");
        var local = await fonteChuva.LocalDeObservacaoAsync(estacaoId, ct)
            ?? throw Falta("A estação ou célula da apólice não tem local de observação com pêntadas.");
        var provincia = local.Provincia ?? (await estacoes.GetByIdAsync(estacaoId, ct))?.Provincia
            ?? throw Falta($"O local {local.Codigo} não tem província: não há atribuição de fontes para o consenso.");

        var pentadas = AgregacaoPentadas.Pentadas(inicio, fim);
        if (pentadas.Count == 0 || pentadas[0].Inicio != inicio || pentadas[^1].Fim != fim)
            throw Falta($"A janela de {inicio:yyyy-MM-dd} a {fim:yyyy-MM-dd} não coincide com pêntadas inteiras " +
                        "(começa no dia 1, 6, 11, 16, 21 ou 26 e acaba no fim de uma pêntada).");

        var p = await LeitorParametros.ObterAsync(parametros,
            [CodigosParametros.NormalAnoInicio, CodigosParametros.NormalAnoFim, CodigosParametros.NormalPercentil], clock.Hoje, ct);
        int anoIni = (int)p[CodigosParametros.NormalAnoInicio].Valor, anoFim = (int)p[CodigosParametros.NormalAnoFim].Valor;
        var percentil = p[CodigosParametros.NormalPercentil].Valor.ToString("0.##", CultureInfo.InvariantCulture);

        var cons = await consenso.CalcularAsync(provincia, local.Id, inicio, fim, ct);
        var todasFontes = await fontes.ListAsync(ct);
        var idPorCodigo = todasFontes.ToDictionary(f => f.Codigo, f => f.Id, StringComparer.OrdinalIgnoreCase);
        var tipoPorCodigo = todasFontes.ToDictionary(f => f.Codigo, f => f.Tipo, StringComparer.OrdinalIgnoreCase);
        // Modelo nacional combinado (fecho dos dados, D8): decisora terrestre (estação) com confirmação por satélite (grelha) atribuída
        // e activa → a confirmação é obrigatória; sem ela o estado é no máximo Preliminar.
        var exigeSatelite = false;
        var semSatelite = false;
        var acumulados = new Dictionary<Guid, IReadOnlyList<AcumuladoPentada>>();
        var climas = new Dictionary<Guid, IReadOnlyList<ClimatologiaPentada>>();

        decimal chuva = 0m, normal = 0m, confirmacao = 0m;
        var confirmacaoCompleta = true;
        var contingencia = false;
        var usadas = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
        var evidencia = new List<string> { $"Dados: pêntadas do local {local.Codigo} ({provincia.GetDescription()}), normal {anoIni}–{anoFim} percentil {percentil}." };
        var faltas = new List<string>();

        foreach (var pc in cons.Pentadas)
        {
            var quando = $"{pc.Inicio:yyyy-MM-dd} a {pc.Fim:yyyy-MM-dd}";
            if (pc.Decisora is not { } dec || !idPorCodigo.TryGetValue(dec.FonteCodigo, out var fonteId))
            {
                faltas.Add($"{quando}: nenhuma fonte principal ou de contingência com valor");
                continue;
            }
            contingencia |= dec.Papel == PapelFonte.Contingencia;
            usadas.Add(dec.FonteCodigo);

            if (!acumulados.TryGetValue(fonteId, out var acs))
                acumulados[fonteId] = acs = await volume.AcumuladosAsync(local.Id, fonteId, inicio.Year, fim.Year, ct);
            var ac = acs.FirstOrDefault(a => a.Inicio == pc.Inicio && a.Fim == pc.Fim);
            if (ac?.Milimetros is not { } mm || ac.CompletudePct < Completa)
            {
                faltas.Add($"{quando}: pêntada de {dec.FonteCodigo} {(ac is null ? "por calcular" : $"incompleta ({ac.CompletudePct:0.#} %)")}");
                continue;
            }

            if (!climas.TryGetValue(fonteId, out var cl))
                climas[fonteId] = cl = (await volume.ClimatologiaAsync(local.Id, fonteId, ct))
                    .Where(c => c.AnoInicio == anoIni && c.AnoFim == anoFim).ToList();
            var norm = cl.FirstOrDefault(c => c.PentadaDoAno == ac.PentadaDoAno) is { } c ? Percentil(c.PercentisJson, percentil) : null;
            if (norm is null)
            {
                faltas.Add($"{quando}: sem climatologia {anoIni}–{anoFim} (percentil {percentil}) de {dec.FonteCodigo}");
                continue;
            }

            chuva += mm;
            normal += norm.Value;
            var satelites = pc.Outras.Where(o => o.Papel == PapelFonte.Confirmacao && tipoPorCodigo.GetValueOrDefault(o.FonteCodigo) == TipoFonteDados.Grelha).ToList();
            var terrestre = tipoPorCodigo.GetValueOrDefault(dec.FonteCodigo) == TipoFonteDados.Estacao;
            if (terrestre && satelites.Count > 0) exigeSatelite = true;
            var conf = terrestre && satelites.Count > 0
                ? satelites.FirstOrDefault(o => o.Milimetros is not null)
                : pc.Outras.FirstOrDefault(o => o.Papel == PapelFonte.Confirmacao && o.Milimetros is not null);
            if (terrestre && satelites.Count > 0 && conf is null) semSatelite = true;
            if (conf is null) confirmacaoCompleta = false; else confirmacao += conf.Milimetros!.Value;
            evidencia.Add($"Pêntada {quando}: {mm.ToMm()} ({dec.FonteCodigo}, {dec.Papel.GetDescription().ToLowerInvariant()}), " +
                          $"normal {norm.Value.ToMm()}{(conf is null ? "" : $", confirmação {conf.FonteCodigo} {conf.Milimetros!.Value.ToMm()}")}.");
        }

        if (faltas.Count > 0)
            throw Falta($"Faltam dados em {faltas.Count} de {cons.Pentadas.Count} pêntadas: {string.Join("; ", faltas)}. Em falta não é zero: não se calcula.");
        if (normal <= 0)
            throw Falta("A normal da janela é zero: sem base para comparar a chuva.");

        // Simuladas (fecho dos dados, D6): nunca contam para um consenso concordante nem para ordens de pagamento automáticas.
        var idsUsadas = usadas.Select(c => idPorCodigo[c]).ToList();
        var simuladas = dadosQualidade is not null && await dadosQualidade.ContarSimuladasAsync(local.Id, idsUsadas, inicio, fim, ct) > 0;
        if (simuladas) evidencia.Add($"{DadosSimulados}: há valores simulados na janela; nunca decidem um pagamento automático.");
        if (exigeSatelite)
            evidencia.Add(semSatelite
                ? $"{SemConfirmacaoSatelite}: o modelo combinado (estação + satélite) pede a estimativa por satélite em todas as pêntadas; falta em pelo menos uma."
                : "Modelo combinado: estação e satélite presentes em todas as pêntadas (a diferença é comparada com a tolerância entre fontes).");

        // Contingência a decidir = a fonte principal faltou: dados preliminares (vai à revisão, nunca aprovação automática).
        var estado = contingencia || semSatelite || simuladas ? EstadoConsensoJanela.Preliminar : EstadoConsensoJanela.Concordante;
        evidencia.Add($"Consenso: {estado.GetDescription()}{(contingencia ? " (decidiu a fonte de contingência)" : "")}.");

        // Fonte crítica (fecho dos dados, D3): se todas as fontes que decidiram estão Críticas e a janela é recente, Suspenso.
        string? suspensao = null;
        if (qualidade is not null)
        {
            var janelaDias = (await parametros.GetByCodigoAsync(CodigosParametros.FrescuraJanelaDias, ct))?.Valor ?? 30m;
            if (fim >= clock.Hoje.AddDays(-(int)janelaDias))
            {
                var criticas = new List<string>();
                foreach (var (codigo, id) in usadas.Select(c => (c, idPorCodigo[c])))
                    if (await qualidade.SaudeLocalAsync(id, local.Id, ct) is { Estado: SaudeDados.Critica } sd)
                        criticas.Add($"{codigo} ({string.Join(" ", sd.Motivos)})");
                if (criticas.Count > 0 && criticas.Count == usadas.Count)
                {
                    suspensao = $"{FonteCritica}: o evento depende só de fontes em estado crítico — {string.Join("; ", criticas)}";
                    evidencia.Add(suspensao + ".");
                }
            }
        }
        return new ChuvaJanela(chuva, normal, confirmacaoCompleta ? confirmacao : null, estado, string.Join("+", usadas), local.Codigo, evidencia, suspensao);
    }

    private static decimal? Percentil(string json, string chave)
    {
        try
        {
            var d = JsonSerializer.Deserialize<Dictionary<string, decimal?>>(json);
            return d is not null && d.TryGetValue(chave, out var v) ? v : null;
        }
        catch (JsonException) { return null; }
    }

    private static ValidacaoException Falta(string mensagem) => new(SemDados, "janela", mensagem);
}
