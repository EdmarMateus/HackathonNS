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
/// a leitura nem o evento, e não volta a notificar. Só a PRIMEIRA leitura de cada fase notifica.
/// </summary>
public class IngestaoChuvaIdempotenteTests
{
    private static readonly DateOnly Sementeira = new(2026, 8, 1);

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

    /// <summary>Motor mínimo: conta os dias com leitura na janela de cada fase.</summary>
    internal sealed class MotorFalso(ProdutoSeguro produto, ObservacaoRepositorioFalso obs) : IMotorParametricoService
    {
        public Task<IReadOnlyList<AvaliacaoFaseResponse>> AvaliarApoliceAsync(Apolice apolice, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<AvaliacaoFaseResponse>>(produto.Fases.Select(f =>
            {
                var ini = apolice.DataSementeira.AddDays(f.DiaInicio);
                var fim = apolice.DataSementeira.AddDays(f.DiaFim);
                var l = obs.Observacoes.Where(o => o.EstacaoId == apolice.EstacaoId && o.Data >= ini && o.Data <= fim).ToList();
                return new AvaliacaoFaseResponse(f.Id, f.Nome, ini, fim, f.PesoCapital, 0m, f.GatilhoMm, f.SaidaMm,
                    l.Sum(o => o.Milimetros), l.Count, f.DiaFim - f.DiaInicio + 1, EstadoAvaliacaoFase.EmObservacao, "Em observação",
                    null, null, "", "", "", [], [], []);
            }).ToList());
    }

    private static (EventoProcessor Proc, ObservacaoRepositorioFalso Obs, EventosFalsos Ev, NotificacaoFalsa Notif, EstacaoMeteorologica Est, ProdutoSeguro Prod) Montar()
    {
        var est = new EstacaoMeteorologica { Nome = "[DEMO] Estação", Provincia = Provincia.Huambo };
        var prod = Fixtures.Milho();
        var produtos = new ProdutoRepositorioFalso();
        produtos.Produtos.Add(prod);
        var apolices = new ApoliceRepositorioFalso();
        apolices.Apolices.Add(new Apolice { Numero = "AP-T", EstacaoId = est.Id, ProdutoId = prod.Id, Capital = 500_000m, DataSementeira = Sementeira, Estado = EstadoApolice.Activa });
        var obs = new ObservacaoRepositorioFalso();
        var ev = new EventosFalsos();
        var notif = new NotificacaoFalsa();
        var estacoes = new EstacaoRepositorioFalso();
        estacoes.Estacoes.Add(est);
        var proc = new EventoProcessor(estacoes, obs, ev, apolices, produtos, new MotorFalso(prod, obs), notif,
            new FonteChuvaService(estacoes, new OpcoesCobertura()), new CasoRegistoFalso(),
            new RelogioFixo(Sementeira.AddDays(120)), new UnitOfWorkFalso());
        return (proc, obs, ev, notif, est, prod);
    }

    [Fact]
    public async Task RepetirOMesmoDia_NaoDuplicaLeituraEventoNemNotificacao()
    {
        var (proc, obs, ev, notif, est, prod) = Montar();
        var dia = Sementeira.AddDays(prod.Fases[0].DiaInicio + 2);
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
    public async Task SoAPrimeiraLeituraDaFaseNotifica_NaoUmaPorDia()
    {
        var (proc, _, _, notif, est, prod) = Montar();
        var f1 = prod.Fases[0];
        for (var i = 0; i < 5; i++)
            await proc.ProcessarChuvaAsync(new ChuvaInametRequest(est.Id, Sementeira.AddDays(f1.DiaInicio + i), 3m), OrigemDados.Inamet, CancellationToken.None);

        Assert.Single(notif.Enviadas);
        Assert.Contains("primeira leitura", notif.Enviadas[0].Titulo);
    }

    [Fact]
    public async Task CorrigirOValorDoMesmoDia_ActualizaSemNovaLeituraNemNotificacao()
    {
        var (proc, obs, _, notif, est, prod) = Montar();
        var dia = Sementeira.AddDays(prod.Fases[0].DiaInicio);
        await proc.ProcessarChuvaAsync(new ChuvaInametRequest(est.Id, dia, 10m), OrigemDados.Inamet, CancellationToken.None);
        await proc.ProcessarChuvaAsync(new ChuvaInametRequest(est.Id, dia, 14m), OrigemDados.Inamet, CancellationToken.None);

        Assert.Single(obs.Observacoes);
        Assert.Equal(14m, obs.Observacoes[0].Milimetros);
        Assert.Single(notif.Enviadas);
    }
}
