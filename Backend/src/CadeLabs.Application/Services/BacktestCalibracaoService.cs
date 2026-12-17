using System.Text.Json;
using CadeLabs.Application.Auditoria;
using CadeLabs.Application.Calculators;
using CadeLabs.Application.Configuracao;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Parametros;
using CadeLabs.Application.Trabalhos;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;

namespace CadeLabs.Application.Services;

public interface IBacktestCalibracaoService
{
    Task<TrabalhoResponse> PedirBacktestAsync(BacktestRequest request, CancellationToken ct);
    Task<TrabalhoResponse> GetAsync(Guid id, TipoTrabalho tipo, CancellationToken ct);
    Task<TrabalhoResponse> PedirCalibracaoAsync(CalibracaoRequest request, CancellationToken ct);
    /// <summary>Cria versões Provisorio dos parâmetros de tolerância a partir de uma calibração concluída. Nunca promove.</summary>
    Task<IReadOnlyList<ParametroActuarialResponse>> ProporParametrosAsync(Guid calibracaoId, ProporParametrosRequest request, CancellationToken ct);
}

/// <summary>Backtest e calibração (fecho dos dados, D9): pedidos validados aqui, cálculo em trabalhos de segundo plano.</summary>
public class BacktestCalibracaoService(
    ITrabalhoService trabalhos,
    ITrabalhoRepository repo,
    ILocalObservacaoRepository locais,
    IFonteDadosRepository fontes,
    IParametroActuarialService parametros,
    IAuditoriaService auditoria,
    IUnitOfWork unitOfWork) : IBacktestCalibracaoService
{
    public const string PedidoInvalido = "PEDIDO_INVALIDO";
    public const string NaoConcluida = "CALIBRACAO_NAO_CONCLUIDA";

    public async Task<TrabalhoResponse> PedirBacktestAsync(BacktestRequest r, CancellationToken ct)
    {
        var erros = new Dictionary<string, string[]>();
        if (r.AnoInicio < 1950 || r.AnoFim > 2100 || r.AnoFim < r.AnoInicio || r.AnoFim - r.AnoInicio > 80)
            erros["anoFim"] = ["Anos entre 1950 e 2100, fim ≥ início, no máximo 81 anos."];
        if (r.MesInicio is < 1 or > 12 || r.DiaInicio is not (1 or 6 or 11 or 16 or 21 or 26))
            erros["diaInicio"] = ["A janela começa no início de uma pêntada (dia 1, 6, 11, 16, 21 ou 26)."];
        if (r.DuracaoDias <= 0 || r.DuracaoDias % 5 != 0 || r.DuracaoDias > 180)
            erros["duracaoDias"] = ["Múltiplo de 5 dias, até 180."];
        if (erros.Count > 0) throw new ValidacaoException(PedidoInvalido, "Pedido de backtest inválido.", erros);
        _ = await locais.GetByIdAsync(r.LocalObservacaoId, ct) ?? throw new NotFoundException("Local de observação não encontrado.");
        _ = await fontes.GetByIdAsync(r.FonteDadosId, ct) ?? throw new NotFoundException("Fonte de dados não encontrada.");
        var (t, _) = await trabalhos.EnfileirarAsync(TipoTrabalho.Backtest, r, null, ct);
        await auditoria.RegistarAsync(AccoesAuditoria.ExecutarBacktest, EntidadesAuditoria.Trabalho, t.Id,
            $"Backtest pedido: local {r.LocalObservacaoId}, fonte {r.FonteDadosId}, {r.AnoInicio}–{r.AnoFim}, janela {r.DiaInicio}/{r.MesInicio} + {r.DuracaoDias} dias.", ct);
        await unitOfWork.SaveChangesAsync(ct);
        return t;
    }

    public async Task<TrabalhoResponse> GetAsync(Guid id, TipoTrabalho tipo, CancellationToken ct)
    {
        var t = await repo.GetByIdAsync(id, ct);
        if (t is null || t.Tipo != tipo) throw new NotFoundException(tipo == TipoTrabalho.Backtest ? "Backtest não encontrado." : "Calibração não encontrada.");
        return await trabalhos.GetAsync(id, ct);
    }

    public async Task<TrabalhoResponse> PedirCalibracaoAsync(CalibracaoRequest r, CancellationToken ct)
    {
        if (r.Fim < r.Inicio || r.Fim.DayNumber - r.Inicio.DayNumber > 366 * 50)
            throw new ValidacaoException(PedidoInvalido, "fim", "Período inválido (fim ≥ início, até 50 anos).");
        if (r.Regioes?.Any(x => !Enum.IsDefined(x)) == true) throw new ValidacaoException(PedidoInvalido, "regioes", "Região desconhecida.");
        _ = await fontes.GetByIdAsync(r.ReferenciaFonteDadosId, ct) ?? throw new NotFoundException("Fonte de referência não encontrada.");
        foreach (var id in r.FonteDadosIds ?? [])
            _ = await fontes.GetByIdAsync(id, ct) ?? throw new NotFoundException("Fonte de dados não encontrada.");
        var (t, _) = await trabalhos.EnfileirarAsync(TipoTrabalho.Calibracao, r, null, ct);
        await auditoria.RegistarAsync(AccoesAuditoria.ExecutarCalibracao, EntidadesAuditoria.Trabalho, t.Id,
            $"Calibração pedida contra a fonte {r.ReferenciaFonteDadosId}, {r.Inicio:yyyy-MM-dd} a {r.Fim:yyyy-MM-dd}.", ct);
        await unitOfWork.SaveChangesAsync(ct);
        return t;
    }

    public async Task<IReadOnlyList<ParametroActuarialResponse>> ProporParametrosAsync(Guid calibracaoId, ProporParametrosRequest request, CancellationToken ct)
    {
        var t = await GetAsync(calibracaoId, TipoTrabalho.Calibracao, ct);
        if (t.Estado != EstadoTrabalho.Concluido || t.Resultado is not { } res)
            throw new ConflitoException(NaoConcluida, "A calibração ainda não terminou (ou falhou): não há valores para propor.");
        var resultado = res.Deserialize<ResultadoCalibracao>(new JsonSerializerOptions(JsonSerializerDefaults.Web))
                        ?? throw new ConflitoException(NaoConcluida, "Resultado da calibração ilegível.");
        var rmse = resultado.Linhas.Where(l => l.Total.RmseMm is not null && l.Total.Pares >= resultado.ParesMinimos).Select(l => l.Total.RmseMm!.Value).ToList();
        if (rmse.Count == 0)
            throw new RegraNegocioException("SEM_PARES_SUFICIENTES", "Nenhuma fonte e região com pares suficientes: nada a propor.",
                new Dictionary<string, string[]> { ["calibracao"] = ["SEM_PARES_SUFICIENTES"] });
        var motivo = string.IsNullOrWhiteSpace(request?.Motivo) ? $"Proposta da calibração {calibracaoId}." : request!.Motivo!.Trim();
        // Tolerância entre fontes = maior RMSE entre as regiões com pares suficientes (conservador); margem de erro = mediana dos RMSE.
        var ordenados = rmse.OrderBy(x => x).ToList();
        var mediana = ordenados[ordenados.Count / 2];
        var propostos = new List<ParametroActuarialResponse>();
        foreach (var (codigo, valor, metodo) in new[]
                 {
                     (CodigosParametros.FontesToleranciaMm, Math.Ceiling(ordenados[^1]), "maior RMSE (mm por pêntada) entre fonte e referência nas regiões calibradas"),
                     (CodigosParametros.MargemErroFonteMm, Math.Ceiling(mediana), "mediana dos RMSE (mm por pêntada) entre fonte e referência")
                 })
        {
            propostos.Add(await parametros.AlterarAsync(codigo, new AlterarParametroRequest(valor, EstadoParametro.Provisorio,
                $"Calibração {calibracaoId}: {metodo}. Provisório: só a homologação do Gestor o promove.", $"Calibração {calibracaoId}", null, null,
                null, null, motivo, OrigemParametro.Backtest, metodo, resultado.Inicio, resultado.Fim), ct));
        }
        await auditoria.RegistarAsync(AccoesAuditoria.ProporParametrosCalibracao, EntidadesAuditoria.Trabalho, calibracaoId,
            $"Propostos (Provisorio): {string.Join("; ", propostos.Select(p => $"{p.Codigo} = {p.Valor}"))}.", ct);
        await unitOfWork.SaveChangesAsync(ct);
        return propostos;
    }
}

public record LinhaCalibracao(string Fonte, RegiaoClimatica Regiao, MetricasCalibracao Total, MetricasCalibracao EpocaChuvosa, MetricasCalibracao EpocaSeca,
    Guid? MargemId, string? Erro);

public record ResultadoCalibracao(string Referencia, DateOnly Inicio, DateOnly Fim, int ParesMinimos, decimal LimiarSecoMm, IReadOnlyList<LinhaCalibracao> Linhas,
    IReadOnlyList<string> Notas);

/// <summary>Executa o backtest (trabalho Backtest).</summary>
public class BacktestExecutor(IRepositorioVolume volume, IParametroActuarialRepository parametros, IClock clock) : IExecutorTrabalho
{
    public TipoTrabalho Tipo => TipoTrabalho.Backtest;

    public async Task<object?> ExecutarAsync(TrabalhoSegundoPlano trabalho, IProgressoTrabalho progresso, CancellationToken ct)
    {
        var e = EntradaTrabalho.Ler<BacktestRequest>(trabalho);
        var p = await LeitorParametros.ObterAsync(parametros, [.. PremioNiveisCalculator.CodigosNecessarios, CodigosParametros.CalibracaoAnosMin], clock.Hoje, ct);
        var acumulados = await volume.AcumuladosAsync(e.LocalObservacaoId, e.FonteDadosId, e.AnoInicio, e.AnoFim + 1, ct);
        var clima = await volume.ClimatologiaAsync(e.LocalObservacaoId, e.FonteDadosId, ct);
        var pentadas = e.DuracaoDias / 5;
        var anos = new List<AnoBacktest>();
        for (var ano = e.AnoInicio; ano <= e.AnoFim; ano++)
        {
            var ini = new DateOnly(ano, e.MesInicio, e.DiaInicio);
            var fim = ini.AddDays(e.DuracaoDias - 1);
            var janela = acumulados.Where(a => a.Inicio >= ini && a.Inicio <= fim).ToList();
            var completas = janela.Count == pentadas && janela.All(a => a.CompletudePct >= 100m && a.Milimetros is not null);
            var normais = janela.Select(a => clima.FirstOrDefault(c => c.PentadaDoAno == a.PentadaDoAno) is { } c ? P50(c.PercentisJson) : null).ToList();
            anos.Add(completas && normais.All(n => n is not null)
                ? new AnoBacktest(ano, janela.Sum(a => a.Milimetros!.Value), normais.Sum(n => n!.Value))
                : new AnoBacktest(ano, null, null));
        }
        await progresso.ReportarAsync(90, $"{anos.Count} anos lidos.", ct);
        return BacktestCalculator.Calcular(anos, PremioNiveisCalculator.NiveisDe(p), p[CodigosParametros.CarregamentoTotalPct].Valor,
            (int)p[CodigosParametros.CalibracaoAnosMin].Valor);
    }

    private static decimal? P50(string json)
    {
        try { return JsonSerializer.Deserialize<Dictionary<string, decimal?>>(json)?.GetValueOrDefault("50"); }
        catch (JsonException) { return null; }
    }
}

/// <summary>
/// Calibração (trabalho Calibracao): por fonte × região, compara com a referência por pêntada (viés, RMSE, correlação, concordância na
/// detecção de pêntadas secas), no total e por época (chuvosa/seca), e grava a margem de erro Proposta que alimenta o consenso
/// (Divergente, Limítrofe). PUT /fontes/{id}/margens continua a poder sobrepor.
/// </summary>
public class CalibracaoExecutor(IFonteDadosService fonteDados, IFonteDadosRepository fontes, IParametroActuarialRepository parametros,
    OpcoesQualidade opcoesQualidade, IClock clock) : IExecutorTrabalho
{
    public TipoTrabalho Tipo => TipoTrabalho.Calibracao;

    public async Task<object?> ExecutarAsync(TrabalhoSegundoPlano trabalho, IProgressoTrabalho progresso, CancellationToken ct)
    {
        var e = EntradaTrabalho.Ler<CalibracaoRequest>(trabalho);
        var p = await LeitorParametros.ObterAsync(parametros, [CodigosParametros.CalibracaoParesMin, CodigosParametros.CalibracaoPentadaSecaMm], clock.Hoje, ct);
        var paresMin = (int)p[CodigosParametros.CalibracaoParesMin].Valor;
        var seco = p[CodigosParametros.CalibracaoPentadaSecaMm].Valor;
        var todas = await fontes.ListAsync(ct);
        var referencia = todas.First(f => f.Id == e.ReferenciaFonteDadosId);
        var alvo = (e.FonteDadosIds is { Count: > 0 } ids ? todas.Where(f => ids.Contains(f.Id)) : todas.Where(f => f.Activa && f.Id != referencia.Id)).ToList();
        var regioes = e.Regioes is { Count: > 0 } r ? r : Enum.GetValues<RegiaoClimatica>();
        var linhas = new List<LinhaCalibracao>();
        var feitos = 0;
        foreach (var fonte in alvo)
            foreach (var regiao in regioes)
            {
                ct.ThrowIfCancellationRequested();
                feitos++;
                var chuvosos = opcoesQualidade.MesesChuvosos(regiao.ToString());
                try
                {
                    var comp = await fonteDados.CompararAsync(fonte.Id, referencia.Id, regiao, e.Inicio, e.Fim, ct);
                    var pares = comp.Linhas.Where(l => l.MilimetrosA is not null && l.MilimetrosB is not null)
                        .Select(l => (l.Inicio.Month, A: l.MilimetrosA!.Value, B: l.MilimetrosB!.Value)).ToList();
                    Guid? margem = null;
                    if (pares.Count >= paresMin)
                        margem = (await fonteDados.CalcularMargemAsync(fonte.Id, referencia.Id, regiao, e.Inicio, e.Fim, ct)).Id;
                    linhas.Add(new LinhaCalibracao(fonte.Codigo, regiao,
                        BacktestCalculator.Metricas(pares.Select(x => (x.A, x.B)).ToList(), seco),
                        BacktestCalculator.Metricas(pares.Where(x => chuvosos.Contains(x.Month)).Select(x => (x.A, x.B)).ToList(), seco),
                        BacktestCalculator.Metricas(pares.Where(x => !chuvosos.Contains(x.Month)).Select(x => (x.A, x.B)).ToList(), seco),
                        margem, pares.Count < paresMin ? $"PARES_INSUFICIENTES: {pares.Count} (mínimo {paresMin}); sem margem gravada." : null));
                }
                catch (DomainException ex)
                {
                    var vazio = new MetricasCalibracao(0, null, null, null, null, null);
                    linhas.Add(new LinhaCalibracao(fonte.Codigo, regiao, vazio, vazio, vazio, null, ex.Message));
                }
                await progresso.ReportarAsync(feitos * 100 / Math.Max(1, alvo.Count * regioes.Count), $"{feitos} de {alvo.Count * regioes.Count} pares fonte × região.", ct);
            }
        return new ResultadoCalibracao(referencia.Codigo, e.Inicio, e.Fim, paresMin, seco, linhas,
        [
            "Margens gravadas como Proposta (só alimentam o consenso depois da homologação em PUT /fontes/{id}/margens, como antes).",
            "Para propor tolerâncias: POST /calibracao/{id}/propor-parametros (cria versões Provisorio; nunca promove)."
        ]);
    }
}
