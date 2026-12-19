using CadeLabs.Application.Configuracao;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Services;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Interfaces;

namespace CadeLabs.Tests;

/// <summary>
/// POST /eventos/inamet/chuva é idempotente por (estação, data): repetir o mesmo dia não duplica
/// a leitura nem o evento, e não volta a notificar. Só a PRIMEIRA leitura do período notifica.
/// </summary>
public class IngestaoChuvaIdempotenteTests
{
    private static readonly DateOnly Inicio = Fixtures.PeriodoInicio;

    internal sealed class EventosFalsos : IEventoRecebidoRepository
    {
        public List<EventoRecebido> Eventos { get; } = [];
        public Task<EventoRecebido?> GetAsync(OrigemDados fonte, TipoEvento tipo, string descricao, CancellationToken ct) =>
            Task.FromResult(Eventos.FirstOrDefault(x => x.Fonte == fonte && x.Tipo == tipo && x.Descricao == descricao));
        public Task<IReadOnlyList<EventoRecebido>> ListRecentesAsync(int limite, CancellationToken ct) => Task.FromResult<IReadOnlyList<EventoRecebido>>(Eventos);
        public Task<IReadOnlyList<EventoRecebido>> ListAsync(OrigemDados fonte, TipoEvento tipo, Provincia provincia, DateTime desde, CancellationToken ct) => Task.FromResult<IReadOnlyList<EventoRecebido>>(Eventos);
        public Task<IReadOnlyList<EventoRecebido>> ListByProvinciaAsync(Provincia provincia, DateTime desde, int limite, CancellationToken ct) => Task.FromResult<IReadOnlyList<EventoRecebido>>(Eventos);
        public Task AddAsync(EventoRecebido evento, CancellationToken ct) { Eventos.Add(evento); return Task.CompletedTask; }
    }

    private static (EventoProcessor Proc, ObservacaoRepositorioFalso Obs, EventosFalsos Ev, NotificacaoFalsa Notif, EstacaoMeteorologica Est) Montar()
    {
        var est = new EstacaoMeteorologica { Nome = "[DEMO] Estação", Provincia = Provincia.Huambo };
        var apolices = new ApoliceRepositorioFalso();
        apolices.Apolices.Add(Fixtures.Apolice(estacao: est.Id));
        var obs = new ObservacaoRepositorioFalso();
        var ev = new EventosFalsos();
        var notif = new NotificacaoFalsa();
        var estacoes = new EstacaoRepositorioFalso();
        estacoes.Estacoes.Add(est);
        var proc = new EventoProcessor(estacoes, obs, ev, apolices, notif,
            new FonteChuvaService(estacoes, new OpcoesCobertura()), new CasoRegistoFalso(),
            new RelogioFixo(Inicio.AddDays(120)), new UnitOfWorkFalso());
        return (proc, obs, ev, notif, est);
    }

    [Fact]
    public async Task RepetirOMesmoDia_NaoDuplicaLeituraEventoNemNotificacao()
    {
        var (proc, obs, ev, notif, est) = Montar();
        var dia = Inicio.AddDays(2);
        var pedido = new ChuvaInametRequest(est.Id, dia, 12.5m);

        var r1 = await proc.ProcessarChuvaAsync(pedido, OrigemDados.Inamet, CancellationToken.None);
        var r2 = await proc.ProcessarChuvaAsync(pedido, OrigemDados.Inamet, CancellationToken.None);

        Assert.Single(obs.Observacoes);
        Assert.Single(ev.Eventos);
        Assert.True(r1.EventoNovo);
        Assert.False(r2.EventoNovo);
        Assert.Equal(1, r1.NotificacoesChuvaCriadas);
        Assert.Equal(0, r2.NotificacoesChuvaCriadas);
        Assert.Single(notif.Enviadas);
    }

    [Fact]
    public async Task SoAPrimeiraLeituraDoPeriodoNotifica_NaoUmaPorDia()
    {
        var (proc, _, _, notif, est) = Montar();
        for (var i = 0; i < 5; i++)
            await proc.ProcessarChuvaAsync(new ChuvaInametRequest(est.Id, Inicio.AddDays(i), 3m), OrigemDados.Inamet, CancellationToken.None);

        Assert.Single(notif.Enviadas);
        Assert.Contains("Primeira leitura", notif.Enviadas[0].Titulo);
    }

    [Fact]
    public async Task CorrigirOValorDoMesmoDia_ActualizaSemNovaLeituraNemNotificacao()
    {
        var (proc, obs, _, notif, est) = Montar();
        var dia = Inicio;
        await proc.ProcessarChuvaAsync(new ChuvaInametRequest(est.Id, dia, 10m), OrigemDados.Inamet, CancellationToken.None);
        await proc.ProcessarChuvaAsync(new ChuvaInametRequest(est.Id, dia, 14m), OrigemDados.Inamet, CancellationToken.None);

        Assert.Single(obs.Observacoes);
        Assert.Equal(14m, obs.Observacoes[0].Milimetros);
        Assert.Single(notif.Enviadas);
    }
}
