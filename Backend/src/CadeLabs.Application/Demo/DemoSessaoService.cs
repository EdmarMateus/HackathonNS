using System.ComponentModel;
using CadeLabs.Application.Auditoria;
using CadeLabs.Application.Calculators;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Parametros;
using CadeLabs.Application.Services;
using CadeLabs.Application.Subscricao;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;
using CadeLabs.Domain.Regras;

namespace CadeLabs.Application.Demo;

/// <summary>Chuva a injectar. O valor é a % da normal do período.</summary>
public enum CenarioChuva
{
    [Description("Normal")] Normal = 100,
    [Description("Seca ligeira")] SecaLigeira = 70,
    [Description("Seca moderada")] SecaModerada = 52,
    [Description("Seca severa")] SecaSevera = 40,
    [Description("Excesso ligeiro")] ExcessoLigeiro = 150,
    [Description("Excesso moderado")] ExcessoModerado = 170
}

public interface IDemoSessaoService
{
    Task<DemoSessaoResponse> ObterAsync(CancellationToken ct);
    /// <summary>Emite uma apólice DEMO da campanha actual numa parcela marcada (substitui a DEMO que lá houver). Pode passar a janela de vendas; fica registado.</summary>
    Task<DemoApoliceResponse> CriarApoliceAsync(Guid parcelaId, CancellationToken ct);
    Task<DemoApoliceResponse> InjectarAsync(Guid apoliceId, CenarioChuva cenario, CancellationToken ct);
    /// <summary>Avança o relógio até à determinação e corre o motor A.5 a A.7.</summary>
    Task<DemoApoliceResponse> AvancarAsync(Guid apoliceId, CancellationToken ct);
    Task<DemoApoliceResponse> ReenviarAsync(Guid apoliceId, CancellationToken ct);
    /// <summary>Apaga 8 dias seguidos da chuva injectada e volta a avaliar.</summary>
    Task<DemoApoliceResponse> FalharAsync(Guid apoliceId, CancellationToken ct);
    Task<DemoReporResponse> ReporAsync(CancellationToken ct);
}

/// <summary>
/// Modo demonstração passo a passo. Só prepara os dados (apólice DEMO e chuva com a fonte DEMO): a cotação, a emissão, o índice, a decisão
/// e a notificação são os dos serviços reais.
/// </summary>
public class DemoSessaoService(
    IDemoSessaoRepository demo,
    IPropostaService propostas,
    IDataSubscricao dataSubscricao,
    IParametroActuarialRepository parametros,
    IEventoSinistroService eventos,
    ISerieIndiceService series,
    IRiscoRepository riscos,
    ICamadasPiloto camadas,
    IAuditoriaService auditoria,
    IUnitOfWork unitOfWork,
    IClock clock,
    IAgenteSistema agente) : IDemoSessaoService
{
    public const string SemChuva = "DEMO_SEM_CHUVA";
    public const string SemEvento = "DEMO_SEM_EVENTO";
    private const int DiasDeFalha = 8, InicioDaFalha = 70;

    public async Task<DemoSessaoResponse> ObterAsync(CancellationToken ct)
    {
        var regras = await RegrasSeguro.LerAsync(parametros, clock.Hoje, ct);
        var parcelas = await demo.ParcelasMarcadasAsync(ct);
        var comCulturas = parcelas.Select(p => p.Parcela.Provincia!.Value).Distinct()
            .Where(p => CulturasDaProvincia.Com(camadas, p, regras.AptidaoProvinciaMinPct).Count > 0).ToHashSet();
        var apolices = new List<DemoApoliceResponse>();
        foreach (var a in await demo.ApolicesAsync(ct)) apolices.Add(await EstadoAsync(a, parcelas, ct));
        return new(parcelas.Where(p => comCulturas.Contains(p.Parcela.Provincia!.Value))
                .Select(p => new DemoParcelaResponse(p.Parcela.Id, p.Parcela.Nome, p.Agricultor, p.Fazenda, p.Parcela.Provincia!.Value, p.Parcela.Cultura, p.Parcela.AreaHectares)).ToList(),
            new[] { CenarioChuva.Normal, CenarioChuva.SecaLigeira, CenarioChuva.SecaModerada, CenarioChuva.SecaSevera, CenarioChuva.ExcessoLigeiro, CenarioChuva.ExcessoModerado }
                .Select(c => new DemoCenarioResponse(c, c.GetDescription(), (int)c)).ToList(), apolices);
    }

    public async Task<DemoApoliceResponse> CriarApoliceAsync(Guid parcelaId, CancellationToken ct)
    {
        var parcela = (await demo.ParcelasMarcadasAsync(ct)).FirstOrDefault(p => p.Parcela.Id == parcelaId)?.Parcela
            ?? throw new NotFoundException("Parcela não encontrada, ou ainda sem contorno no mapa.");
        var regras = await RegrasSeguro.LerAsync(parametros, clock.Hoje, ct);
        if (regras.Periodo(parcela.Cultura, parcela.Provincia!.Value) is not { Periodo: var periodo })
            throw new ConflitoException(CondicoesSubscricao.Parametros, $"Não há período de cobertura de {parcela.Cultura.GetDescription()} nesta província.");
        // Campanha actual: a que está a decorrer ou, entre campanhas, a próxima.
        var ano = clock.Hoje.Year - 1;
        while (periodo.Datas(ano).Fim < clock.Hoje) ano++;
        var fecho = periodo.Datas(ano).Inicio.AddDays(-regras.FechoDias);
        var fora = clock.Hoje > fecho;

        await demo.LimparAsync(parcelaId, ct);
        using var _ = agente.Activar(); // sem vistoria nem separação de funções: quem cria é o Sistema
        using var __ = dataSubscricao.Simular(fora ? fecho : clock.Hoje, true);
        ApoliceResponse apolice;
        try
        {
            var proposta = await propostas.CreateAsync(new CreatePropostaRequest(parcelaId), ct);
            await propostas.AceitarAsync(proposta.Id, new AceitarPropostaRequest(true), ct);
            var pagamento = await propostas.PedirPagamentoAsync(proposta.Id, ct);
            await propostas.SimularConfirmacaoAsync(pagamento.Id, ct);
            apolice = await propostas.EmitirAsync(proposta.Id, ct);
        }
        catch (DomainException)
        {
            await demo.LimparAsync(parcelaId, CancellationToken.None); // não deixa uma proposta DEMO a meio
            throw;
        }
        var texto = $"Apólice de demonstração {apolice.Numero} emitida para a campanha que começa a {periodo.Datas(ano).Inicio.ToData()}."
            + (fora ? $" Ultrapassou a janela de vendas, que fechou a {fecho.ToData()}: só é possível em demonstração." : " Dentro da janela de vendas.");
        await RegistarAsync(apolice.Id, texto, ct);
        return await RespostaAsync(apolice.Id, texto, ct);
    }

    public async Task<DemoApoliceResponse> InjectarAsync(Guid apoliceId, CenarioChuva cenario, CancellationToken ct)
    {
        if (!Enum.IsDefined(cenario)) throw new ValidacaoException("CENARIO_INVALIDO", "cenario", "Cenário de chuva desconhecido.");
        var (a, c) = await ApoliceAsync(apoliceId, ct);
        var dias = Distribuir(await ClimatologiaAsync(c, ct), c.NormalMm * (int)cenario / 100m);
        await demo.LimparEventosAsync(a.Id, ct);
        await demo.GravarChuvaAsync(a.Numero, c.Referencia.LocalId, c.Referencia.Latitude, c.Referencia.Longitude, cenario.GetDescription(), dias, clock.AgoraUtc, ct);
        var texto = $"Chuva injectada na apólice {a.Numero}, fonte {MarcaDemo.Fonte}: {cenario.GetDescription().ToLowerInvariant()} ({(int)cenario} % da normal), {dias.Count} dias.";
        await RegistarAsync(a.Id, texto, ct);
        return await RespostaAsync(a.Id, texto, ct);
    }

    public async Task<DemoApoliceResponse> AvancarAsync(Guid apoliceId, CancellationToken ct)
    {
        var (a, c) = await ApoliceAsync(apoliceId, ct);
        if ((await eventos.ListAsync(a.Id, null, 1, ct)).Count > 0) return await RespostaAsync(a.Id, "O relógio já avançou e o evento já está registado.", ct);
        var chuva = await demo.ChuvaAsync(a.Numero, ct);
        if (chuva.Count == 0) throw new ConflitoException(SemChuva, "Injecte primeiro a chuva do período.");
        var fim = c.PeriodoFim.AddDays((await series.RegrasAsync(ct)).ConsolidacaoDias);
        var e = await eventos.AvaliarAsync(a.Id, false, new SimulacaoEvento(fim, chuva.ToDictionary(x => x.Data, x => x.Mm), 1m,
            $"chuva injectada, cenário {chuva[0].Cenario.ToLowerInvariant()}", MarcaDemo.Fonte), ct);
        var texto = $"Relógio avançado para {fim.ToData()}: índice {e.IndicePct:0.0} %, {e.NivelNome?.ToLowerInvariant() ?? "sem evento"}, {e.EstadoNome.ToLowerInvariant()}.";
        await RegistarAsync(a.Id, texto, ct);
        return await RespostaAsync(a.Id, texto, ct);
    }

    public async Task<DemoApoliceResponse> ReenviarAsync(Guid apoliceId, CancellationToken ct)
    {
        var (a, _) = await ApoliceAsync(apoliceId, ct);
        if ((await eventos.ListAsync(a.Id, null, 1, ct)).Count == 0) throw new ConflitoException(SemEvento, "Ainda não há evento para reenviar: avance primeiro o relógio.");
        var e = await eventos.GerarAsync(new GerarEventoRequest(a.Id), ct);
        return await RespostaAsync(a.Id, $"Duplicado rejeitado: o evento {e.Referencia} já estava registado. Nada foi pago outra vez.", ct) with { Duplicado = e.Duplicado };
    }

    public async Task<DemoApoliceResponse> FalharAsync(Guid apoliceId, CancellationToken ct)
    {
        var (a, c) = await ApoliceAsync(apoliceId, ct);
        if ((await demo.ChuvaAsync(a.Numero, ct)).Count == 0) throw new ConflitoException(SemChuva, "Injecte primeiro a chuva do período.");
        var inicio = c.PeriodoInicio.AddDays(InicioDaFalha);
        var fim = inicio.AddDays(DiasDeFalha - 1);
        await demo.ApagarDiasAsync(a.Numero, inicio, fim, ct);
        await demo.LimparEventosAsync(a.Id, ct);
        var r = await AvancarAsync(a.Id, ct);
        return r with { Mensagem = $"Apagados {DiasDeFalha} dias de chuva, de {inicio.ToData()} a {fim.ToData()}. {r.Mensagem}" };
    }

    public async Task<DemoReporResponse> ReporAsync(CancellationToken ct)
    {
        var n = await demo.LimparAsync(null, ct);
        await auditoria.RegistarAsync(AccoesAuditoria.RemoverDemo, EntidadesAuditoria.Demo, null, $"Demonstração reposta: {n} apólices DEMO e a chuva injectada apagadas.", ct);
        await unitOfWork.SaveChangesAsync(ct);
        return new(n);
    }

    /// <summary>Reparte o total pelos dias, na proporção da climatologia; o último acerto fica no dia mais chuvoso.</summary>
    public static IReadOnlyDictionary<DateOnly, decimal> Distribuir(IReadOnlyDictionary<DateOnly, decimal> climatologia, decimal totalMm)
    {
        var soma = climatologia.Values.Sum();
        var r = climatologia.ToDictionary(x => x.Key, x => Arredondamento.MmGuardado(soma > 0m ? totalMm * x.Value / soma : totalMm / climatologia.Count));
        var maior = r.MaxBy(x => x.Value).Key;
        r[maior] += Arredondamento.MmGuardado(totalMm) - r.Values.Sum();
        return r;
    }

    /// <summary>Chuva média de cada dia do período nos anos da normal: a da estação ou, numa célula, a mensal do CHIRPS repartida pelos dias.</summary>
    private async Task<IReadOnlyDictionary<DateOnly, decimal>> ClimatologiaAsync(CondicoesApolice c, CancellationToken ct)
    {
        var regras = await RegrasSeguro.LerAsync(parametros, clock.Hoje, ct);
        var dias = Enumerable.Range(0, c.PeriodoFim.DayNumber - c.PeriodoInicio.DayNumber + 1).Select(c.PeriodoInicio.AddDays).ToList();
        if (c.Referencia is { EhEstacao: true, LocalId: { } id })
        {
            var media = (await riscos.SerieDiariaAsync(id, new(regras.NormalInicio, 1, 1), new(regras.NormalFim, 12, 31), ct))
                .GroupBy(x => (x.Key.Month, x.Key.Day)).ToDictionary(g => g.Key, g => g.Average(x => x.Value));
            return dias.ToDictionary(d => d, d => media.GetValueOrDefault((d.Month, d.Day)));
        }
        var meses = dias.Select(d => d.Month).Distinct().ToDictionary(m => m, m => Enumerable.Range(regras.NormalInicio, regras.NormalFim - regras.NormalInicio + 1)
            .Select(a => camadas.ChuvaMensal(c.Referencia.Latitude, c.Referencia.Longitude, a, m)).Average() ?? 0m);
        return dias.ToDictionary(d => d, d => meses[d.Month] / DateTime.DaysInMonth(d.Year, d.Month));
    }

    private async Task<(Apolice Apolice, CondicoesApolice Condicoes)> ApoliceAsync(Guid id, CancellationToken ct)
    {
        var a = (await demo.ApolicesAsync(ct)).FirstOrDefault(x => x.Id == id) ?? throw new NotFoundException("Apólice de demonstração não encontrada.");
        return (a, CondicoesApolice.Ler(a.CondicoesJson)!);
    }

    private async Task RegistarAsync(Guid apoliceId, string texto, CancellationToken ct)
    {
        await auditoria.RegistarAsync(AccoesAuditoria.CenarioDemo, EntidadesAuditoria.Demo, apoliceId, texto, ct);
        await unitOfWork.SaveChangesAsync(ct);
    }

    private async Task<DemoApoliceResponse> RespostaAsync(Guid id, string mensagem, CancellationToken ct) =>
        await EstadoAsync((await ApoliceAsync(id, ct)).Apolice, await demo.ParcelasMarcadasAsync(ct), ct) with { Mensagem = mensagem };

    private async Task<DemoApoliceResponse> EstadoAsync(Apolice a, IReadOnlyList<ParcelaDemo> parcelas, CancellationToken ct)
    {
        var c = CondicoesApolice.Ler(a.CondicoesJson)!;
        var p = parcelas.FirstOrDefault(x => x.Parcela.Id == a.ParcelaId);
        var chuva = await demo.ChuvaAsync(a.Numero, ct);
        var total = chuva.Sum(x => x.Mm);
        var dias = c.PeriodoFim.DayNumber - c.PeriodoInicio.DayNumber + 1;
        var evento = (await eventos.ListAsync(a.Id, null, 100, ct)).OrderByDescending(e => e.Nivel).FirstOrDefault();
        var aviso = evento is null ? null : await demo.NotificacaoDoEventoAsync(a.Id, ct);
        var operador = evento is not null && (evento.Estado == EstadoEventoSinistro.EmRevisao || evento.Decisoes.Count > 0);
        return new(a.Id, a.Numero, a.ParcelaId, p?.Parcela.Nome ?? "", p?.Agricultor ?? "", c.Cultura, c.Campanha, c.PeriodoInicio, c.PeriodoFim, Arredondamento.Mm(c.NormalMm),
            c.Referencia.Nome, a.Capital, a.PremioTotal, c.PeriodoFim.AddDays((await series.RegrasAsync(ct)).ConsolidacaoDias),
            chuva.Count == 0 ? null : new(MarcaDemo.Fonte, chuva[0].Cenario, Arredondamento.Mm(total), Arredondamento.Mm(total / c.NormalMm * 100m), chuva.Count, dias - chuva.Count),
            evento, evento is null ? null : operador ? "Operador" : "Automática", evento?.Motivos ?? [], aviso is null ? null : new(aviso.Titulo, aviso.Mensagem));
    }
}
