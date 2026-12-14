using CadeLabs.Application.Configuracao;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Trabalhos;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;
using CadeLabs.Infrastructure.Persistence;
using CadeLabs.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;

namespace CadeLabs.Tests;

/// <summary>Relógio que os testes fazem andar.</summary>
public class RelogioManual(DateTime inicio) : IClock
{
    public DateTime AgoraUtc { get; set; } = inicio;
    public DateOnly Hoje => DateOnly.FromDateTime(AgoraUtc);
    public DateOnly ParaDataLuanda(DateTime utc) => DateOnly.FromDateTime(utc.AddHours(1));
    public DateTime ParaUtc(DateOnly data, TimeOnly hora) => DateTime.SpecifyKind(data.ToDateTime(hora).AddHours(-1), DateTimeKind.Utc);
}

/// <summary>Executor configurável: conta execuções e faz o que o teste mandar.</summary>
public class ExecutorFalso : IExecutorTrabalho
{
    public TipoTrabalho Tipo => TipoTrabalho.RecalcularPentadas;
    public int Execucoes;
    public Func<IProgressoTrabalho, CancellationToken, Task<object?>> Fazer { get; set; } = (_, _) => Task.FromResult<object?>(new { ok = true });
    public Task<object?> ExecutarAsync(TrabalhoSegundoPlano trabalho, IProgressoTrabalho progresso, CancellationToken ct)
    {
        Interlocked.Increment(ref Execucoes);
        return Fazer(progresso, ct);
    }
}

public class MotorTrabalhosTests : IDisposable
{
    private readonly ServiceProvider _sp;
    private readonly RelogioManual _relogio = new(new DateTime(2026, 12, 14, 10, 0, 0, DateTimeKind.Utc));
    private readonly ExecutorFalso _executor = new();
    private readonly OpcoesTrabalhos _opcoes = new() { MaxTentativas = 3, EsperaBaseSegundos = 15, PosseSegundos = 60, Concorrencia = 2 };

    public MotorTrabalhosTests()
    {
        var bd = $"motor-{Guid.NewGuid()}";
        var sc = new ServiceCollection();
        sc.AddDbContext<AppDbContext>(o => o.UseInMemoryDatabase(bd).ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning)));
        sc.AddScoped<ITrabalhoRepository, TrabalhoRepository>();
        sc.AddScoped<IExecutorTrabalho>(_ => _executor);
        _sp = sc.BuildServiceProvider();
    }

    public void Dispose() => _sp.Dispose();

    private MotorTrabalhos Motor() => new(_sp.GetRequiredService<IServiceScopeFactory>(), _opcoes, _relogio);

    private async Task<Guid> CriarAsync()
    {
        using var s = _sp.CreateScope();
        var db = s.ServiceProvider.GetRequiredService<AppDbContext>();
        var t = new TrabalhoSegundoPlano { Tipo = TipoTrabalho.RecalcularPentadas, Mensagem = "Na fila.", CriadoPor = "teste", ProximaTentativa = _relogio.AgoraUtc };
        db.Trabalhos.Add(t);
        await db.SaveChangesAsync();
        return t.Id;
    }

    private async Task<TrabalhoSegundoPlano> LerAsync(Guid id)
    {
        using var s = _sp.CreateScope();
        return await s.ServiceProvider.GetRequiredService<AppDbContext>().Trabalhos.AsNoTracking().SingleAsync(t => t.Id == id);
    }

    [Fact]
    public async Task Sucesso_FicaConcluidoCom100EResultado()
    {
        var id = await CriarAsync();
        var motor = Motor();
        Assert.Equal([id], await motor.ReclamarAsync(5, default));
        await motor.ExecutarAsync(id, default);
        var t = await LerAsync(id);
        Assert.Equal((EstadoTrabalho.Concluido, 100, 1), (t.Estado, t.Progresso, t.Tentativas));
        Assert.Contains("\"ok\":true", t.ResultadoJson);
    }

    [Fact]
    public async Task WorkerMorreAMeio_OutroArranqueRetomaDepoisDaPosse_EOAntigoNaoGravaNada()
    {
        var id = await CriarAsync();
        var antigo = Motor();
        await antigo.ReclamarAsync(1, default);                 // o processo morre aqui (Render adormece)

        var novo = Motor();
        Assert.Empty(await novo.ReclamarAsync(1, default));      // a posse ainda é do antigo
        _relogio.AgoraUtc = _relogio.AgoraUtc.AddSeconds(_opcoes.PosseSegundos + 1);
        Assert.Equal([id], await novo.ReclamarAsync(1, default));
        Assert.Contains("Retomado", (await LerAsync(id)).Mensagem);
        await novo.ExecutarAsync(id, default);

        await antigo.ExecutarAsync(id, default);                // o antigo "acorda": já não é dono, não executa
        var t = await LerAsync(id);
        Assert.Equal((EstadoTrabalho.Concluido, 2), (t.Estado, t.Tentativas));
        Assert.Equal(1, _executor.Execucoes);
    }

    [Fact]
    public async Task ParagemOrdenadaAMeio_VoltaAPendenteSemGastarTentativa_EDepoisConclui()
    {
        var id = await CriarAsync();
        var comecou = new TaskCompletionSource();
        _executor.Fazer = async (_, ct) => { comecou.SetResult(); await Task.Delay(Timeout.Infinite, ct); return null; };
        var motor = Motor();
        await motor.ReclamarAsync(1, default);
        using var paragem = new CancellationTokenSource();
        var execucao = motor.ExecutarAsync(id, paragem.Token);
        await comecou.Task;
        await paragem.CancelAsync();
        await execucao;
        var t = await LerAsync(id);
        Assert.Equal((EstadoTrabalho.Pendente, 0), (t.Estado, t.Tentativas));
        Assert.Contains("retoma no próximo arranque", t.Mensagem);

        _executor.Fazer = (_, _) => Task.FromResult<object?>(null);
        var reinicio = Motor();
        Assert.Equal([id], await reinicio.ReclamarAsync(1, default));
        await reinicio.ExecutarAsync(id, default);
        Assert.Equal(EstadoTrabalho.Concluido, (await LerAsync(id)).Estado);
    }

    [Fact]
    public async Task ErroPassageiro_NovaTentativaComEsperaCrescente_ATeFalhar()
    {
        var id = await CriarAsync();
        _executor.Fazer = (_, _) => throw new InvalidOperationException("base ocupada");
        var motor = Motor();
        var esperas = new List<TimeSpan>();
        for (var i = 0; i < 3; i++)
        {
            Assert.Equal([id], await motor.ReclamarAsync(1, default));
            await motor.ExecutarAsync(id, default);
            var t = await LerAsync(id);
            if (t.Estado == EstadoTrabalho.Pendente)
            {
                esperas.Add(t.ProximaTentativa!.Value - _relogio.AgoraUtc);
                Assert.Empty(await motor.ReclamarAsync(1, default)); // ainda não chegou a hora
                _relogio.AgoraUtc = t.ProximaTentativa.Value;
            }
        }
        Assert.Equal([TimeSpan.FromSeconds(15), TimeSpan.FromSeconds(30)], esperas);
        var fim = await LerAsync(id);
        Assert.Equal((EstadoTrabalho.Falhou, 3), (fim.Estado, fim.Tentativas));
        Assert.Contains("base ocupada", fim.Mensagem);
    }

    [Fact]
    public async Task ErroDeValidacao_FalhaLogoSemRepetir()
    {
        var id = await CriarAsync();
        _executor.Fazer = (_, _) => throw new ValidacaoException("FICHEIRO_VAZIO", "ficheiro", "Vazio.");
        var motor = Motor();
        await motor.ReclamarAsync(1, default);
        await motor.ExecutarAsync(id, default);
        var t = await LerAsync(id);
        Assert.Equal((EstadoTrabalho.Falhou, 1), (t.Estado, t.Tentativas));
        Assert.Contains("FICHEIRO_VAZIO", t.Mensagem);
    }

    [Fact]
    public async Task CancelamentoPedidoDuranteAExecucao_ParaNoProximoProgresso()
    {
        var id = await CriarAsync();
        var noMeio = new TaskCompletionSource();
        var podeContinuar = new TaskCompletionSource();
        _executor.Fazer = async (p, ct) =>
        {
            await p.ReportarAsync(10, "a meio", ct);
            noMeio.SetResult();
            await podeContinuar.Task;
            await p.ReportarAsync(50, "mais", ct);   // aqui vê o pedido e pára
            return new { naoDeviaChegar = true };
        };
        var motor = Motor();
        await motor.ReclamarAsync(1, default);
        var execucao = motor.ExecutarAsync(id, default);
        await noMeio.Task;
        using (var s = _sp.CreateScope())
        {
            var db = s.ServiceProvider.GetRequiredService<AppDbContext>();
            (await db.Trabalhos.SingleAsync(t => t.Id == id)).CancelamentoPedido = true;
            await db.SaveChangesAsync();
        }
        podeContinuar.SetResult();
        await execucao;
        var fim = await LerAsync(id);
        Assert.Equal(EstadoTrabalho.Cancelado, fim.Estado);
        Assert.Null(fim.ResultadoJson);
    }

    [Fact]
    public async Task TempoLimite_CancelaATentativaEContaComoFalhada()
    {
        _opcoes.TempoLimiteSegundosPorTipo[TipoTrabalho.RecalcularPentadas] = 1;
        var id = await CriarAsync();
        _executor.Fazer = async (_, ct) => { await Task.Delay(Timeout.Infinite, ct); return null; };
        var motor = Motor();
        await motor.ReclamarAsync(1, default);
        await motor.ExecutarAsync(id, default);
        var t = await LerAsync(id);
        Assert.Equal((EstadoTrabalho.Pendente, 1), (t.Estado, t.Tentativas));
        Assert.Contains("tempo limite", t.Mensagem);
    }

    [Fact]
    public async Task DoisWorkersComAMesmaVersao_SoUmGanha()
    {
        var id = await CriarAsync();
        using var s1 = _sp.CreateScope();
        using var s2 = _sp.CreateScope();
        var r1 = s1.ServiceProvider.GetRequiredService<ITrabalhoRepository>();
        var r2 = s2.ServiceProvider.GetRequiredService<ITrabalhoRepository>();
        var t1 = (await r1.GetByIdAsync(id, default))!;
        var t2 = (await r2.GetByIdAsync(id, default))!;
        t1.Estado = t2.Estado = EstadoTrabalho.EmCurso;
        t1.Worker = "A";
        t2.Worker = "B";
        Assert.True(await r1.TentarGravarAsync(t1, default));
        Assert.False(await r2.TentarGravarAsync(t2, default));
        Assert.Equal("A", (await LerAsync(id)).Worker);
    }

    [Fact]
    public async Task CorrerAsync_ProcessaAFilaComConcorrenciaLimitada_EParaComOToken()
    {
        var ids = new List<Guid>();
        for (var i = 0; i < 5; i++) ids.Add(await CriarAsync());
        var emSimultaneo = 0;
        var maximo = 0;
        _executor.Fazer = async (_, ct) =>
        {
            var n = Interlocked.Increment(ref emSimultaneo);
            lock (ids) maximo = Math.Max(maximo, n);
            await Task.Delay(100, ct);
            Interlocked.Decrement(ref emSimultaneo);
            return null;
        };
        _opcoes.IntervaloSondagemSegundos = 1;
        var motor = Motor();
        using var paragem = new CancellationTokenSource();
        var corrida = motor.CorrerAsync(paragem.Token);
        for (var i = 0; i < 100 && _executor.Execucoes < 5; i++) await Task.Delay(100);
        for (var i = 0; i < 50; i++)
        {
            var estados = await Task.WhenAll(ids.Select(LerAsync));
            if (estados.All(t => t.Estado == EstadoTrabalho.Concluido)) break;
            await Task.Delay(100);
        }
        await paragem.CancelAsync();
        await corrida;
        Assert.All(await Task.WhenAll(ids.Select(LerAsync)), t => Assert.Equal(EstadoTrabalho.Concluido, t.Estado));
        Assert.InRange(maximo, 1, _opcoes.Concorrencia);
        Assert.False(motor.Activo);
    }
}
