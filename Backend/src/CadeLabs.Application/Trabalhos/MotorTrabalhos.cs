using CadeLabs.Application.Configuracao;
using CadeLabs.Application.Interfaces;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace CadeLabs.Application.Trabalhos;

/// <summary>
/// Motor da fila de trabalhos (tabela). Cada ciclo reclama trabalhos prontos com concorrência optimista (o token Versao:
/// dois workers não pegam no mesmo), corre-os cada um no seu scope e grava o desfecho.
/// Retoma: um trabalho EmCurso cuja posse expirou (processo morto ou adormecido) volta a ser reclamado. Os executores são
/// idempotentes, por isso repetir não duplica. Paragem ordenada: o trabalho volta a Pendente sem gastar tentativa.
/// </summary>
public class MotorTrabalhos(IServiceScopeFactory scopes, OpcoesTrabalhos opcoes, IClock clock) : IEstadoWorker
{
    private IServiceScopeFactory Scopes => scopes;
    private OpcoesTrabalhos Opcoes => opcoes;
    private IClock Clock => clock;
    private int _emCurso;
    public string WorkerId { get; } = $"{Environment.MachineName}:{Environment.ProcessId}:{Guid.NewGuid():N}"[..^24];
    public bool Activo { get; private set; }
    public DateTime? UltimoCicloUtc { get; private set; }
    public int EmCurso => _emCurso;

    /// <summary>Ciclo contínuo até <paramref name="paragem"/>. Nunca lança (um erro de base de dados espera e tenta de novo).</summary>
    public async Task CorrerAsync(CancellationToken paragem)
    {
        Activo = true;
        using var vagas = new SemaphoreSlim(Math.Max(1, opcoes.Concorrencia));
        var tarefas = new List<Task>();
        try
        {
            while (!paragem.IsCancellationRequested)
            {
                try
                {
                    UltimoCicloUtc = clock.AgoraUtc;
                    var livres = vagas.CurrentCount;
                    if (livres > 0)
                        foreach (var id in await ReclamarAsync(livres, paragem))
                        {
                            await vagas.WaitAsync(paragem);
                            tarefas.Add(Task.Run(async () =>
                            {
                                try { await ExecutarAsync(id, paragem); }
                                finally { vagas.Release(); }
                            }, CancellationToken.None));
                        }
                    tarefas.RemoveAll(t => t.IsCompleted);
                }
                catch (OperationCanceledException) when (paragem.IsCancellationRequested) { break; }
                catch (Exception) { /* base indisponível: tenta no próximo ciclo */ }
                try { await Task.Delay(TimeSpan.FromSeconds(Math.Max(1, opcoes.IntervaloSondagemSegundos)), paragem); }
                catch (OperationCanceledException) { break; }
            }
            await Task.WhenAll(tarefas);
        }
        finally { Activo = false; }
    }

    /// <summary>Reclama até <paramref name="maximo"/> trabalhos prontos para este worker. Devolve os Ids reclamados.</summary>
    public async Task<IReadOnlyList<Guid>> ReclamarAsync(int maximo, CancellationToken ct)
    {
        using var scope = scopes.CreateScope();
        var repo = scope.ServiceProvider.GetRequiredService<ITrabalhoRepository>();
        var agora = clock.AgoraUtc;
        var reclamados = new List<Guid>();
        foreach (var t in await repo.ListProntosAsync(agora, maximo * 3, ct))
        {
            if (reclamados.Count >= maximo) break;
            var retoma = t.Estado == EstadoTrabalho.EmCurso;
            t.Estado = EstadoTrabalho.EmCurso;
            t.Tentativas++;
            t.Worker = WorkerId;
            t.IniciadoEm = agora;
            t.BloqueadoAte = agora.AddSeconds(opcoes.PosseSegundos);
            t.Mensagem = retoma
                ? $"Retomado depois de uma interrupção (tentativa {t.Tentativas})."
                : $"Em curso (tentativa {t.Tentativas}).";
            if (await repo.TentarGravarAsync(t, ct)) reclamados.Add(t.Id);
        }
        return reclamados;
    }

    /// <summary>Corre um trabalho já reclamado por este worker e grava o desfecho.</summary>
    public async Task ExecutarAsync(Guid id, CancellationToken paragem)
    {
        Interlocked.Increment(ref _emCurso);
        try { await ExecutarInternoAsync(id, paragem); }
        finally { Interlocked.Decrement(ref _emCurso); }
    }

    private async Task ExecutarInternoAsync(Guid id, CancellationToken paragem)
    {
        TipoTrabalho tipo;
        using (var scope = scopes.CreateScope())
        {
            var t = await scope.ServiceProvider.GetRequiredService<ITrabalhoRepository>().GetByIdAsync(id, paragem);
            if (t is null || t.Worker != WorkerId || t.Estado != EstadoTrabalho.EmCurso) return;
            tipo = t.Tipo;
        }

        using var cancelado = new CancellationTokenSource();
        using var limite = new CancellationTokenSource(opcoes.TempoLimite(tipo));
        using var ligado = CancellationTokenSource.CreateLinkedTokenSource(paragem, cancelado.Token, limite.Token);
        var posse = new Posse(this, id, cancelado);
        using var batimento = new CancellationTokenSource();
        var tarefaBatimento = BaterAsync(posse, batimento.Token);

        object? resultado = null;
        Exception? erro = null;
        try
        {
            using var scope = scopes.CreateScope();
            var executor = scope.ServiceProvider.GetServices<IExecutorTrabalho>().FirstOrDefault(e => e.Tipo == tipo)
                           ?? throw new ValidacaoException("TIPO_SEM_EXECUTOR", "tipo", $"Não há executor para {tipo}.");
            var trabalho = await scope.ServiceProvider.GetRequiredService<ITrabalhoRepository>().GetByIdAsync(id, ligado.Token)
                           ?? throw new NotFoundException("Trabalho não encontrado.");
            resultado = await executor.ExecutarAsync(trabalho, posse, ligado.Token);
        }
        catch (Exception e) { erro = e; }
        finally
        {
            await batimento.CancelAsync();
            try { await tarefaBatimento; } catch (OperationCanceledException) { }
        }

        if (posse.Perdida) return; // outro worker retomou-o: o desfecho é dele
        await Desfecho(id, erro, resultado, paragem.IsCancellationRequested, cancelado.IsCancellationRequested, limite.IsCancellationRequested);
    }

    private async Task Desfecho(Guid id, Exception? erro, object? resultado, bool parou, bool cancelado, bool expirou)
    {
        for (var tentativa = 0; tentativa < 5; tentativa++)
        {
            using var scope = scopes.CreateScope();
            var repo = scope.ServiceProvider.GetRequiredService<ITrabalhoRepository>();
            var t = await repo.GetByIdAsync(id, CancellationToken.None);
            if (t is null || t.Worker != WorkerId || t.Estado != EstadoTrabalho.EmCurso) return;
            var agora = clock.AgoraUtc;
            t.BloqueadoAte = null;
            if (erro is null)
            {
                t.Estado = EstadoTrabalho.Concluido;
                t.Progresso = 100;
                t.Mensagem = "Concluído.";
                t.ResultadoJson = resultado is null ? null : EntradaTrabalho.Serializar(resultado);
                t.TerminadoEm = agora;
            }
            else if (cancelado || t.CancelamentoPedido)
            {
                t.Estado = EstadoTrabalho.Cancelado;
                t.Mensagem = "Cancelado a pedido. O que já estava gravado de ficheiros completos mantém-se (cada ficheiro é tudo ou nada).";
                t.TerminadoEm = agora;
            }
            else if (parou && !expirou && erro is OperationCanceledException)
            {
                // Paragem ordenada (reinício, Render a adormecer): volta à fila sem gastar a tentativa.
                t.Estado = EstadoTrabalho.Pendente;
                t.Tentativas = Math.Max(0, t.Tentativas - 1);
                t.ProximaTentativa = agora;
                t.Worker = null;
                t.Mensagem = "Interrompido pela paragem do serviço; retoma no próximo arranque.";
            }
            else
            {
                var definitivo = erro is ValidacaoException or NotFoundException or AccaoNaoPermitidaException;
                var motivo = expirou
                    ? $"Passou o tempo limite de {opcoes.TempoLimite(t.Tipo).TotalSeconds:0} s."
                    : erro is ValidacaoException v ? $"{v.Codigo}: {v.Message}" : $"{erro.GetType().Name}: {erro.Message}";
                if (definitivo || t.Tentativas >= opcoes.MaxTentativas)
                {
                    t.Estado = EstadoTrabalho.Falhou;
                    t.Mensagem = $"Falhou{(definitivo ? "" : $" depois de {t.Tentativas} tentativas")}. {motivo}";
                    t.TerminadoEm = agora;
                }
                else
                {
                    var espera = EsperaCrescente.Calcular(t.Tentativas, opcoes.EsperaBaseSegundos, opcoes.EsperaMaximaSegundos);
                    t.Estado = EstadoTrabalho.Pendente;
                    t.ProximaTentativa = agora + espera;
                    t.Worker = null;
                    t.Mensagem = $"Tentativa {t.Tentativas} falhou ({motivo}); nova tentativa dentro de {espera.TotalSeconds:0} s.";
                }
            }
            if (await repo.TentarGravarAsync(t, CancellationToken.None)) return;
        }
    }

    private async Task BaterAsync(Posse posse, CancellationToken ct)
    {
        var intervalo = TimeSpan.FromSeconds(Math.Max(1, opcoes.PosseSegundos / 3.0));
        while (!ct.IsCancellationRequested)
        {
            try { await Task.Delay(intervalo, ct); }
            catch (OperationCanceledException) { return; }
            try { await posse.RenovarAsync(null, null, ct); }
            catch (OperationCanceledException) { return; }
            catch (Exception) { /* falha passageira: tenta no próximo batimento */ }
        }
    }

    /// <summary>Progresso e renovação da posse, sempre noutro scope (fora da transacção do executor).</summary>
    private sealed class Posse(MotorTrabalhos motor, Guid id, CancellationTokenSource cancelar) : IProgressoTrabalho
    {
        private readonly SemaphoreSlim _um = new(1, 1);
        public bool Perdida { get; private set; }

        public async Task ReportarAsync(int percentagem, string mensagem, CancellationToken ct)
        {
            await RenovarAsync(Math.Clamp(percentagem, 0, 99), mensagem, ct);
            if (Perdida || cancelar.IsCancellationRequested) ct.ThrowIfCancellationRequested();
        }

        public async Task RenovarAsync(int? percentagem, string? mensagem, CancellationToken ct)
        {
            await _um.WaitAsync(ct);
            try
            {
                for (var i = 0; i < 3; i++)
                {
                    using var scope = motor.Scopes.CreateScope();
                    var repo = scope.ServiceProvider.GetRequiredService<ITrabalhoRepository>();
                    var t = await repo.GetByIdAsync(id, ct);
                    if (t is null || t.Worker != motor.WorkerId || t.Estado != EstadoTrabalho.EmCurso)
                    {
                        Perdida = true;
                        await cancelar.CancelAsync();
                        return;
                    }
                    if (t.CancelamentoPedido) await cancelar.CancelAsync();
                    if (percentagem is { } p) t.Progresso = p;
                    if (mensagem is not null) t.Mensagem = mensagem;
                    t.BloqueadoAte = motor.Clock.AgoraUtc.AddSeconds(motor.Opcoes.PosseSegundos);
                    if (await repo.TentarGravarAsync(t, ct)) return;
                }
            }
            finally { _um.Release(); }
        }
    }
}
