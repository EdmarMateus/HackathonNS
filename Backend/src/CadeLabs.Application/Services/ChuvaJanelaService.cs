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
public record ChuvaJanela(decimal ChuvaMm, decimal NormalMm, decimal? ConfirmacaoMm, EstadoConsensoJanela Consenso, string Fonte,
    string LocalCodigo, IReadOnlyList<string> Evidencia);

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
    IClock clock) : IChuvaJanelaService
{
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
        var idPorCodigo = (await fontes.ListAsync(ct)).ToDictionary(f => f.Codigo, f => f.Id, StringComparer.OrdinalIgnoreCase);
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
            var conf = pc.Outras.FirstOrDefault(o => o.Papel == PapelFonte.Confirmacao && o.Milimetros is not null);
            if (conf is null) confirmacaoCompleta = false; else confirmacao += conf.Milimetros!.Value;
            evidencia.Add($"Pêntada {quando}: {mm.ToMm()} ({dec.FonteCodigo}, {dec.Papel.GetDescription().ToLowerInvariant()}), " +
                          $"normal {norm.Value.ToMm()}{(conf is null ? "" : $", confirmação {conf.FonteCodigo} {conf.Milimetros!.Value.ToMm()}")}.");
        }

        if (faltas.Count > 0)
            throw Falta($"Faltam dados em {faltas.Count} de {cons.Pentadas.Count} pêntadas: {string.Join("; ", faltas)}. Em falta não é zero: não se calcula.");
        if (normal <= 0)
            throw Falta("A normal da janela é zero: sem base para comparar a chuva.");

        // Contingência a decidir = a fonte principal faltou: dados preliminares (vai à revisão, nunca aprovação automática).
        var estado = contingencia ? EstadoConsensoJanela.Preliminar : EstadoConsensoJanela.Concordante;
        evidencia.Add($"Consenso: {estado.GetDescription()}{(contingencia ? " (decidiu a fonte de contingência)" : "")}.");
        return new ChuvaJanela(chuva, normal, confirmacaoCompleta ? confirmacao : null, estado, string.Join("+", usadas), local.Codigo, evidencia);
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
