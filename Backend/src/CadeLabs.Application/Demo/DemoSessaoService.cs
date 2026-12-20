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
    Task<DemoApoliceResponse> ObterApoliceAsync(Guid apoliceId, CancellationToken ct);
    /// <summary>Uma proposta real já aceite: salta a vistoria, paga o prémio (simulado) e emite a apólice.</summary>
    Task<DemoApoliceResponse> ConcluirPropostaAsync(Guid propostaId, CancellationToken ct);
    /// <summary>Excesso ligeiro a meio do período, pago; a chuva continua, sobe a moderado e paga-se só a diferença.</summary>
    Task<DemoApoliceResponse> SubirExcessoAsync(Guid apoliceId, CancellationToken ct);
    /// <summary>Paga (simulado) o que está aprovado. O que ainda está em revisão espera pela decisão do Operador.</summary>
    Task<DemoApoliceResponse> PagarAsync(Guid apoliceId, CancellationToken ct);
    /// <summary>Cria um agricultor, uma parcela e uma apólice e corre a seca moderada até à notificação.</summary>
    Task<DemoPercursoResponse> PercorrerAsync(CancellationToken ct);
    Task<DemoReporResponse> ReporAsync(CancellationToken ct);
}

/// <summary>
/// Modo demonstração passo a passo, em apólices DEMO ou em apólices reais. Só prepara os dados (chuva com a fonte DEMO): a cotação, a emissão, o índice, a decisão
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
    IAgenteSistema agente,
    IDemoFluxoService fluxo,
    IDemoRepository demoAgricultores) : IDemoSessaoService
{
    public const string SemChuva = "DEMO_SEM_CHUVA";
    public const string SemEvento = "DEMO_SEM_EVENTO";
    public const string EventoReal = "APOLICE_COM_EVENTO_REAL";
    public const string SemExcesso = "APOLICE_SEM_EXCESSO";
    public const string NadaAPagar = "DEMO_NADA_A_PAGAR";
    private const int LimiteListas = 50;
    private static readonly PessoaDemo Percurso = new("[DEMO] Percurso completo", "demo.percurso@cadelabs.ao", "DEMOP001", "923000201");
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
                .Select(c => new DemoCenarioResponse(c, c.GetDescription(), (int)c)).ToList(), apolices,
            (await demo.ApolicesReaisAsync(LimiteListas, ct)).Select(a => new DemoApoliceRealResponse(a.Id, a.Numero, a.Parcela, a.Agricultor, a.Cultura)).ToList(),
            (await demo.PropostasPorConcluirAsync(LimiteListas, ct))
                .Select(p => new DemoPropostaResponse(p.Id, p.Referencia, p.Parcela, p.Agricultor, p.Cultura, p.Estado.GetDescription(), p.Premio)).ToList());
    }

    public Task<DemoApoliceResponse> ObterApoliceAsync(Guid apoliceId, CancellationToken ct) => RespostaAsync(apoliceId, "", ct);

    public async Task<DemoApoliceResponse> ConcluirPropostaAsync(Guid propostaId, CancellationToken ct)
    {
        if ((await demo.PropostasPorConcluirAsync(int.MaxValue, ct)).All(p => p.Id != propostaId))
            throw new NotFoundException("Proposta não encontrada, ainda por aceitar pelo cliente ou já emitida.");
        using var _ = agente.Activar(); // sem vistoria: fica dito na auditoria
        var pagamento = await propostas.PedirPagamentoAsync(propostaId, ct);
        await propostas.SimularConfirmacaoAsync(pagamento.Id, ct);
        var apolice = await propostas.EmitirAsync(propostaId, ct);
        var texto = $"Apólice {apolice.Numero} emitida em demonstração: prémio de {pagamento.Valor.ToValor()} Kz pago (simulado), sem vistoria do inspector.";
        await RegistarAsync(apolice.Id, texto, ct);
        return await RespostaAsync(apolice.Id, texto, ct);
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
        // Numa apólice real já decidida com dados reais a demonstração não entra: o desconto do que já foi pago deixava de bater certo.
        if ((await eventos.ListAsync(a.Id, null, 100, ct)).Any(e => !MarcaDemo.EhEvento(e.Referencia)))
            throw new ConflitoException(EventoReal, $"A apólice {a.Numero} já tem um evento decidido com dados reais: escolha outra.");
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
        var e = await AvaliarAsync(a.Id, chuva, fim, ct);
        var texto = $"Relógio avançado para {fim.ToData()}: índice {e.IndicePct:0.0} %, {e.NivelNome?.ToLowerInvariant() ?? "sem evento"}, {e.EstadoNome.ToLowerInvariant()}.";
        await RegistarAsync(a.Id, texto, ct);
        return await RespostaAsync(a.Id, texto, ct);
    }

    private Task<EventoSinistroResponse> AvaliarAsync(Guid apoliceId, IReadOnlyList<ChuvaDemo> chuva, DateOnly hoje, CancellationToken ct) =>
        eventos.AvaliarAsync(apoliceId, false, new SimulacaoEvento(hoje, chuva.ToDictionary(x => x.Data, x => x.Mm), 1m,
            $"chuva injectada, cenário {chuva[0].Cenario.ToLowerInvariant()}", MarcaDemo.Fonte), ct);

    public async Task<DemoApoliceResponse> SubirExcessoAsync(Guid apoliceId, CancellationToken ct)
    {
        var (a, c) = await ApoliceAsync(apoliceId, ct);
        if (c.Tabela().Excesso.OrderBy(n => n.Grau).FirstOrDefault() is not { } primeiro)
            throw new ConflitoException(SemExcesso, $"A apólice {a.Numero} só cobre a seca: escolha uma com excesso de chuva.");
        await InjectarAsync(a.Id, CenarioChuva.ExcessoModerado, ct);
        var chuva = await demo.ChuvaAsync(a.Numero, ct);
        var consolidacao = (await series.RegrasAsync(ct)).ConsolidacaoDias;
        decimal soma = 0m, limite = primeiro.LimitePct * c.NormalMm / 100m;
        var passou = chuva.First(x => (soma += x.Mm) > limite).Data;

        var antes = await AvaliarAsync(a.Id, chuva, passou.AddDays(consolidacao), ct);
        if (antes.OrdemPagamentoEm is not null) antes = await eventos.ConfirmarPagamentoSimuladoAsync(antes.Id, ct);
        var depois = await AvaliarAsync(a.Id, chuva, c.PeriodoFim.AddDays(consolidacao), ct);
        var texto = $"A {passou.ToData()} a chuva passou {primeiro.LimitePct:0.##} % da normal: {antes.NivelNome?.ToLowerInvariant()}, {antes.ValorCalculado.ToValor()} Kz. " +
                    $"No fim do período subiu a {depois.IndicePct:0.0} %: {depois.NivelNome?.ToLowerInvariant()}, paga-se só a diferença, {depois.ValorCalculado.ToValor()} Kz.";
        await RegistarAsync(a.Id, texto, ct);
        return await RespostaAsync(a.Id, texto, ct);
    }

    public async Task<DemoApoliceResponse> PagarAsync(Guid apoliceId, CancellationToken ct)
    {
        var (a, _) = await ApoliceAsync(apoliceId, ct);
        var lista = (await eventos.ListAsync(a.Id, null, 100, ct)).Where(e => MarcaDemo.EhEvento(e.Referencia)).ToList();
        var aprovados = lista.Where(e => e.Estado == EstadoEventoSinistro.Aprovado).ToList();
        if (aprovados.Count == 0)
            throw new ConflitoException(NadaAPagar, lista.Any(e => e.Estado == EstadoEventoSinistro.EmRevisao)
                ? "O evento está em revisão: um Operador tem de decidir primeiro." : "Não há indemnização aprovada por pagar.");
        foreach (var e in aprovados)
        {
            // Depois de uma decisão do Operador a ordem é autorizada por quem está aqui: vale a separação de funções.
            if (e.OrdemPagamentoEm is null) await eventos.PagarSimuladoAsync(e.Id, ct);
            await eventos.ConfirmarPagamentoSimuladoAsync(e.Id, ct);
        }
        var texto = $"Indemnização de {aprovados.Sum(e => e.ValorCalculado).ToValor()} Kz paga (simulação) na apólice {a.Numero}.";
        await RegistarAsync(a.Id, texto, ct);
        return await RespostaAsync(a.Id, texto, ct);
    }

    public async Task<DemoPercursoResponse> PercorrerAsync(CancellationToken ct)
    {
        // Repetir reutiliza o mesmo agricultor e a mesma parcela: só recomeça a apólice DEMO.
        if ((await demo.ParcelasMarcadasAsync(ct)).FirstOrDefault(p => p.Agricultor == Percurso.Nome) is { } anterior) await demo.LimparAsync(anterior.Parcela.Id, ct);
        else
        {
            await demoAgricultores.RemoverAgricultoresDemoAsync([Percurso.Email], ct); // um percurso que ficou a meio, sem parcela marcada
            var local = (await riscos.EstacoesComSerieAsync(ct)).Any(e => e.Codigo == DemoFluxoService.Estacao) ? LocalDemo.Dongo : LocalDemo.Huila;
            using (agente.Activar()) await fluxo.CriarParcelaAsync(Percurso, local, 2m, ct);
        }
        var parcela = (await demo.ParcelasMarcadasAsync(ct)).First(p => p.Agricultor == Percurso.Nome).Parcela;

        var emitida = await CriarApoliceAsync(parcela.Id, ct);
        var comChuva = await InjectarAsync(emitida.Id, CenarioChuva.SecaModerada, ct);
        var avaliada = await AvancarAsync(emitida.Id, ct);
        var fim = avaliada.PorPagar ? await PagarAsync(emitida.Id, ct) : avaliada;
        var (chuva, e) = (comChuva.Chuva!, fim.Evento!);
        var taxa = CondicoesApolice.Ler((await ApoliceAsync(emitida.Id, ct)).Apolice.CondicoesJson)!.Limites
            .FirstOrDefault(l => l.Tipo == e.Tipo && l.Grau == e.Nivel)?.IndemnizacaoPct ?? 0m;
        return new(
        [
            new("Agricultor", $"{Percurso.Nome}, com conta de pagamento validada."),
            new("Parcela no mapa", $"{parcela.Nome}, {parcela.AreaMedidaHa?.ToArea()} ha medidos em {parcela.Municipio}. A chuva mede-se em {emitida.Estacao}."),
            new("Simulação e prémio", $"Capital {emitida.Capital.ToValor()} Kz, prémio {emitida.Premio.ToValor()} Kz, pago (simulado)."),
            new("Apólice", $"{emitida.Numero}, de {emitida.Inicio.ToData()} a {emitida.Fim.ToData()}. Normal do período: {emitida.NormalMm.ToMm()}."),
            new("Chuva injectada", $"{chuva.Cenario}: {chuva.TotalMm.ToMm()}, {chuva.PctNormal:0.#} % da normal. Fonte {chuva.Fonte}."),
            new("Relógio", $"Avançado para {fim.AvaliadaEm.ToData()}: fim do período e dados consolidados."),
            new("Gatilho", $"Índice de {e.IndicePct:0.0} %: {e.NivelNome?.ToLowerInvariant() ?? "sem evento"}."),
            new("Indemnização", $"{fim.Capital.ToValor()} Kz × {taxa:0.##} % − {e.JaPago.ToValor()} Kz já pagos = {e.ValorCalculado.ToValor()} Kz."),
            new("Decisão", $"{fim.Decisao}. {string.Join(" ", fim.Porque)}".Trim()),
            new("Pagamento", e.Estado == EstadoEventoSinistro.Pago ? $"Recebido (simulação), referência {e.ReferenciaPagamento}." : $"Ainda não: o evento está {e.EstadoNome.ToLowerInvariant()}."),
            new("Notificação", fim.Notificacao is { } n ? $"{n.Titulo}. {n.Mensagem}" : "Nenhuma.")
        ], fim);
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
        await auditoria.RegistarAsync(AccoesAuditoria.RemoverDemo, EntidadesAuditoria.Demo, null, $"Demonstração reposta: {n} apólices DEMO, os eventos da demonstração e a chuva injectada apagados.", ct);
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
        var a = await demo.ApoliceAsync(id, ct);
        return a is not null && CondicoesApolice.Ler(a.CondicoesJson) is { } c ? (a, c) : throw new NotFoundException("Apólice não encontrada ou que já não está em vigor.");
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
        var todos = (await eventos.ListAsync(a.Id, null, 100, ct)).OrderBy(e => e.Nivel).ToList();
        var evento = todos.LastOrDefault();
        var aviso = evento is null ? null : await demo.NotificacaoDoEventoAsync(a.Id, ct);
        var operador = evento is not null && (evento.Estado == EstadoEventoSinistro.EmRevisao || evento.Decisoes.Count > 0);
        return new(a.Id, a.Numero, a.ParcelaId, p?.Parcela.Nome ?? "", p?.Agricultor ?? "", c.Cultura, c.Campanha, c.PeriodoInicio, c.PeriodoFim, Arredondamento.Mm(c.NormalMm),
            c.Referencia.Nome, a.Capital, a.PremioTotal, c.PeriodoFim.AddDays((await series.RegrasAsync(ct)).ConsolidacaoDias),
            chuva.Count == 0 ? null : new(MarcaDemo.Fonte, chuva[0].Cenario, Arredondamento.Mm(total), Arredondamento.Mm(total / c.NormalMm * 100m), chuva.Count, dias - chuva.Count),
            evento, evento is null ? null : operador ? "Operador" : "Automática", evento?.Motivos ?? [], aviso is null ? null : new(aviso.Titulo, aviso.Mensagem))
        {
            Real = !MarcaDemo.EhApolice(a.Numero), Eventos = todos, PorPagar = todos.Any(e => e.Estado == EstadoEventoSinistro.Aprovado && MarcaDemo.EhEvento(e.Referencia))
        };
    }
}
