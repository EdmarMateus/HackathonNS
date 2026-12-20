using CadeLabs.Application.Seguranca;
using System.Text.Json;
using CadeLabs.Application.Auditoria;
using CadeLabs.Application.Calculators;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Models;
using CadeLabs.Application.Parametros;
using CadeLabs.Application.Subscricao;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;
using CadeLabs.Domain.Regras;

namespace CadeLabs.Application.Services;

/// <summary>
/// Evento e indemnização (Anexo A.5 a A.7). Lê a série diária da localização de referência, determina o que os dados consolidados já
/// permitem, calcula com SinistroCalculator e guarda a evidência. Aprova sozinho só com todas as condições de A.6; senão fica para o
/// Operador, com os motivos. Uma revisão posterior dos dados nunca muda um evento já registado.
/// </summary>
public class EventoSinistroService(
    IEventoSinistroRepository repository,
    IApoliceRepository apoliceRepository,
    IParametroActuarialRepository parametroRepository,
    IParcelaRepository parcelaRepository,
    IAgricultorRepository agricultorRepository,
    ISerieIndiceService series,
    INotificacaoService notificacaoService,
    IAuditoriaService auditoria,
    IActorContext actor,
    IClock clock,
    IUnitOfWork unitOfWork,
    IParametroActuarialService? parametrosActuariais = null,
    IDadosQualidadeRepository? dadosQualidade = null,
    IEventoRecebidoRepository? eventosRecebidos = null,
    IAccoesDisponiveis? accoes = null,
    IPagamentoIndemnizacaoRegisto? pagamentos = null,
    IAgenteSistema? agente = null,
    ISinalGgpnService? sinais = null) : IEventoSinistroService
{
    public const string EstadoInvalido = "EVENTO_ESTADO_INVALIDO";
    public const string MotivoObrigatorio = "DECISAO_SEM_MOTIVO";
    public const string ApoliceNaoActiva = "APOLICE_NAO_ACTIVA";
    public const string SemCondicoes = "APOLICE_SEM_CONDICOES";
    /// <summary>Os dados consolidados ainda não chegam para decidir: há só um estado provisório.</summary>
    public const string PorDeterminar = "EVENTO_POR_DETERMINAR";
    public const string SemConta = "CONTA_PAGAMENTO_EM_FALTA";
    public const string SemValor = "EVENTO_SEM_VALOR";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public Task<EventoSinistroResponse> GerarAsync(GerarEventoRequest r, CancellationToken ct) => AvaliarAsync(r.ApoliceId, false, null, ct);

    public async Task<EventoSinistroResponse> AvaliarAsync(Guid apoliceId, bool automatico, SimulacaoEvento? simulacao, CancellationToken ct)
    {
        var apolice = await apoliceRepository.GetByIdAsync(apoliceId, ct) ?? throw new NotFoundException("Apólice não encontrada.");
        if (apolice.Estado is not (EstadoApolice.Activa or EstadoApolice.Encerrada))
            throw new ConflitoException(ApoliceNaoActiva, $"A apólice {apolice.Numero} está {apolice.Estado.GetDescription()}: não gera eventos.");
        if (CondicoesApolice.Ler(apolice.CondicoesJson) is not { } c)
            throw new ConflitoException(SemCondicoes, $"A apólice {apolice.Numero} é anterior ao Anexo A: não tem período, normal nem tabela gravados.");

        // Um pedido de cada vez por apólice: os descontos dependem do que já foi pago (entre processos, vale o índice único da chave).
        using var bloqueio = await BloquearAsync(apolice.Id.ToString("N"), ct);
        var existentes = await repository.ListAsync(apolice.Id, null, 100, ct);
        // Seca e "sem evento" só se determinam no fim: depois disso a campanha está fechada, mesmo que os dados sejam revistos.
        if (existentes.FirstOrDefault(e => e.Tipo != TipoEventoIndice.Excesso) is { } fechado) return await DuplicadoAsync(fechado, automatico, ct);
        // Uma apólice DEMO só se decide com a chuva injectada: nem o ciclo automático nem um pedido avulso a avaliam com dados reais.
        // Numa apólice real com um evento da demonstração também não se misturam os dois: primeiro repõe-se a demonstração.
        if (simulacao is null && (MarcaDemo.EhApolice(apolice.Numero) || existentes.Any(e => MarcaDemo.EhEvento(e.Referencia))))
            return existentes.MaxBy(e => e.Nivel) is { } registado ? await DuplicadoAsync(registado, automatico, ct)
                : throw new ConflitoException(PorDeterminar, $"A apólice {apolice.Numero} é de demonstração: só se avalia no modo demonstração.");

        var hoje = simulacao?.Hoje ?? clock.Hoje;
        var regras = await series.RegrasAsync(ct);
        var evidencia = await series.LerAsync(c, apolice.EstacaoId, hoje, simulacao, ct);
        var tabela = c.Tabela();
        var det = SerieIndice.Determinar(evidencia.Dias, c.PeriodoInicio, c.PeriodoFim, c.NormalMm, evidencia.NormalConfirmacaoMm, tabela, regras, hoje);
        var excesso = existentes.Where(e => e.Tipo == TipoEventoIndice.Excesso).MaxBy(e => e.Nivel);
        // Um excesso já registado só volta a contar se o nível subir.
        if (excesso is not null && (det?.Nivel is not { Tipo: TipoEventoIndice.Excesso } n || n.Grau <= excesso.Nivel)) return await DuplicadoAsync(excesso, automatico, ct);
        if (det is null)
        {
            var fase = SerieIndice.Fase(evidencia.Dias, c.PeriodoInicio, c.PeriodoFim, regras, hoje);
            throw new ConflitoException(PorDeterminar, fase is FaseIndice.AguardaDados or FaseIndice.Contingencia
                ? $"Ainda faltam dados do fim do período da apólice {apolice.Numero}. Em falta não é zero: não se decide."
                : $"Ainda não há evento na apólice {apolice.Numero}: a seca só se determina a {c.PeriodoFim.AddDays(regras.ConsolidacaoDias).ToData()}, com os dados consolidados.");
        }

        var chave = $"{apolice.Id:N}:{c.Campanha}:{(det.Nivel?.Tipo.ToString() ?? "SemEvento").ToLowerInvariant()}:{det.Nivel?.Grau ?? 0}";
        // Na versão da emissão: mudar uma regra hoje não muda um seguro a decorrer.
        var p = await LeitorParametros.NaDataAsync(parametroRepository, [CodigosParametros.MargemErroFonteMm, CodigosParametros.IndiceDiferencaFontesPp,
            CodigosParametros.AprovacaoAutomaticaLimiarAoa, CodigosParametros.VegetacaoAnomaliaLimiar, CodigosParametros.PagamentoPrazoDiasUteis], apolice.CreatedAt, clock.Hoje, ct);
        var dias = evidencia.Dias.Where(d => d.Data <= det.Ate).ToList();
        evidencia = evidencia with { Dias = dias };
        var origem = simulacao?.Principal is null ? OrigensDadosEvento.Serie : OrigensDadosEvento.Demonstracao;
        var pago = await repository.JaPagoAsync(apolice.Id, ct);
        var sinal = sinais is null ? null : await sinais.AvaliarAsync(c, det.Ate, det.Nivel?.Tipo, ct);
        var entradas = new EntradasSinistro(apolice.Capital, pago.Seca, pago.Excesso, det.ChuvaMm, c.NormalMm, tabela.Niveis,
            det.ConfirmacaoIndicePct is { } ci ? Arredondamento.MmGuardado(ci) : null, evidencia.FonteConfirmacao, p[CodigosParametros.IndiceDiferencaFontesPp].Valor,
            p[CodigosParametros.MargemErroFonteMm].Valor, p[CodigosParametros.AprovacaoAutomaticaLimiarAoa].Valor,
            new VerificacoesPagamento(apolice.DataActivacao is not null, await ParcelaCoincideAsync(apolice, c, ct), ProblemaFonte(det, evidencia, origem, regras), true,
                (await AgricultorAsync(apolice, ct))?.ContaValidadaEm is not null) { Sinal = sinal });
        var res = SinistroCalculator.Avaliar(entradas);

        var evento = new EventoSinistro
        {
            ApoliceId = apolice.Id, JanelaInicio = c.PeriodoInicio, JanelaFim = c.PeriodoFim, Campanha = c.Campanha, Tipo = res.Tipo, Nivel = res.Nivel,
            VersaoRegra = c.Versoes.ProdutoVersao, ChaveIdempotencia = chave, Estado = res.Estado, Fonte = Cortar(evidencia.Fonte, 60), FonteVersao = Cortar(evidencia.Versao, 200),
            MedidoEm = det.Ate, OrigemDados = origem, ChuvaMm = det.ChuvaMm, NormalMm = c.NormalMm, IndicePct = res.IndicePct, ValorCalculado = res.Valor,
            Limitrofe = res.Limitrofe, Consenso = res.Consenso, ExtraidoEm = evidencia.ExtraidoEm, HashDados = evidencia.Hash(),
            EvidenciaJson = JsonSerializer.Serialize(evidencia, Json), EntradasJson = JsonSerializer.Serialize(entradas, Json),
            PassosJson = JsonSerializer.Serialize(Passos(det, evidencia).Concat(res.Passos), Json), MotivosJson = JsonSerializer.Serialize(res.Motivos, Json),
            AlertaRiscoBase = sinal is { Estado: EstadoSinalGgpn.NaoConcorda } ? $"Sinal GGPN: {sinal.Texto}" : await RiscoBaseAsync(apolice, c, det.Nivel, p[CodigosParametros.VegetacaoAnomaliaLimiar].Valor, ct), CreatedAt = clock.AgoraUtc
        };
        if (MarcaDemo.EhApolice(apolice.Numero) || simulacao?.Fonte == MarcaDemo.Fonte) evento.Referencia = MarcaDemo.Evento + MarcaDemo.NovoCodigo();
        await repository.AddAsync(evento, ct);
        if (pagamentos is not null)
            using (agente?.Activar()) // aprovação automática: o pagamento nasce em nome do Sistema, peça quem pedir a avaliação
                await pagamentos.AoAvaliarAsync(evento, false, ct);
        IReadOnlyList<string> avisos = [];
        if (parametrosActuariais is not null)
            avisos = await parametrosActuariais.RegistarUsoAsync(TipoEntidadeParametro.Evento, evento.Id,
                [.. (await parametrosActuariais.EmVigorAsync(CodigosParametros.Evento, ct)).Select(x => p.TryGetValue(x.Codigo, out var daApolice) ? daApolice : x)], null, ct);
        await auditoria.RegistarAsync(AccoesAuditoria.GerarEventoSinistro, EntidadesAuditoria.EventoSinistro, evento.Id,
            $"Estado: — → {evento.Estado}. Apólice {apolice.Numero}, campanha {c.Campanha}, índice {res.IndicePct:0.0} % ({res.NivelNome ?? "sem evento"}), " +
            $"valor calculado {res.Valor.ToValor()} AOA, dados {evento.HashDados![..12]}. {string.Join(" ", res.Motivos)}", ct);
        await NotificarAsync(apolice, evento, res, c, ct);
        try { await unitOfWork.SaveChangesAsync(ct); }
        catch (ChaveDuplicadaException)
        {
            if (await repository.GetByChaveAsync(chave, ct) is { } outro) return await ToResponseAsync(outro, ct) with { Duplicado = true };
            throw;
        }
        // Aprovação automática: a ordem sai logo, em nome do Sistema (A.6).
        if (evento.Estado == EstadoEventoSinistro.Aprovado)
            using (agente?.Activar())
                await PagarSimuladoAsync(evento.Id, ct);
        return await ToResponseAsync(evento, ct) with { Avisos = avisos };
    }

    /// <summary>Pedido repetido (A.5): devolve o evento que já existe; um pedido explícito fica registado, o ciclo automático não.</summary>
    private async Task<EventoSinistroResponse> DuplicadoAsync(EventoSinistro existente, bool automatico, CancellationToken ct)
    {
        if (!automatico)
        {
            await repository.AddDuplicadoAsync(new PedidoDuplicado
            {
                EventoSinistroId = existente.Id, ApoliceId = existente.ApoliceId, Chave = existente.ChaveIdempotencia, PedidoPor = Cortar(SeparacaoFuncoes.Pessoa(actor)?.Nome ?? actor.Nome, 200), RecebidoEm = clock.AgoraUtc
            }, ct);
            await auditoria.RegistarAsync(AccoesAuditoria.EventoDuplicado, EntidadesAuditoria.EventoSinistro, existente.Id,
                $"Pedido duplicado ignorado: o evento {existente.Referencia} já existe (chave {existente.ChaveIdempotencia}).", ct);
            await unitOfWork.SaveChangesAsync(ct);
        }
        return await ToResponseAsync(existente, ct) with { Duplicado = true };
    }

    private static string? ProblemaFonte(DeterminacaoIndice det, EvidenciaIndice ev, string origem, RegrasIndice r) =>
        det.Fase == FaseIndice.Contingencia ? $"A fonte principal não chegou até {r.EsperaMaxDias} dias depois do fim: usou-se o CHIRPS em substituição, com validação do Operador."
        : ev.Simulada && origem != OrigensDadosEvento.Demonstracao ? "Há leituras simuladas na série: nunca se paga com elas sem Operador."
        : det.Qualidade.Problemas.Count > 0 ? string.Join(" ", det.Qualidade.Problemas) : null;

    private static IEnumerable<string> Passos(DeterminacaoIndice det, EvidenciaIndice ev)
    {
        yield return $"Dados: {ev.Fonte}, {ev.Dias.Count} dias até {det.Ate.ToData()}, versão {ev.Versao}, extraídos a {ev.ExtraidoEm:yyyy-MM-dd HH:mm} UTC.";
        if (ev.Nota is not null) yield return $"Demonstração: {ev.Nota}";
        var q = det.Qualidade;
        yield return q.EmFalta == 0 ? "Qualidade: nenhum dia em falta."
            : $"Qualidade: {q.EmFalta} de {q.Dias} dias em falta, falha mais longa de {q.MaiorFalhaDias} dias; {q.EmFalta - q.SemValor} preenchidos com CHIRPS × {ev.FactorCalibracao:0.00}.";
    }

    /// <summary>A parcela continua perto da estação, ou na mesma célula de satélite, que a apólice gravou.</summary>
    private async Task<bool> ParcelaCoincideAsync(Apolice a, CondicoesApolice c, CancellationToken ct)
    {
        if (await parcelaRepository.GetByIdAsync(a.ParcelaId, ct) is not { Latitude: { } lat, Longitude: { } lon }) return false;
        if (!c.Referencia.EhEstacao) return FonteChuva.Celula(lat, lon, ReferenciaService.PassoCelula).Codigo == c.Referencia.Codigo;
        var raio = (await LeitorParametros.NaDataAsync(parametroRepository, [CodigosParametros.ReferenciaRaioKm], a.CreatedAt, clock.Hoje, ct))[CodigosParametros.ReferenciaRaioKm].Valor;
        return (decimal)DistanciaCalculator.Km(lat, lon, c.Referencia.Latitude, c.Referencia.Longitude) < raio;
    }

    private async Task<Agricultor?> AgricultorAsync(Apolice a, CancellationToken ct) =>
        await apoliceRepository.GetAgricultorIdAsync(a.Id, ct) is { } id ? await agricultorRepository.GetByIdAsync(id, ct) : null;

    /// <summary>NDVI da parcela e alertas do GGPEN no período (A.5): só para assinalar incoerências.</summary>
    private async Task<string?> RiscoBaseAsync(Apolice a, CondicoesApolice c, NivelIndice? nivel, decimal limiar, CancellationToken ct)
    {
        var ndvi = dadosQualidade is null ? [] : (await dadosQualidade.ListIndicesAsync(a.ParcelaId, null, c.PeriodoInicio, c.PeriodoFim, ct)).Where(i => i.Anomalia is not null).ToList();
        var alerta = nivel is null && eventosRecebidos is not null
            && (await eventosRecebidos.ListAsync(OrigemDados.Ggpen, TipoEvento.AlertaSeca, c.Parcela.Provincia, c.PeriodoInicio.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc), ct))
                .Any(e => DataDoAlerta(e) is { } d && d >= c.PeriodoInicio && d <= c.PeriodoFim);
        return RiscoBaseCalculator.Avaliar(nivel, ndvi.Count == 0 ? null : ndvi.Average(i => i.Anomalia!.Value), limiar, alerta);
    }

    private static DateOnly? DataDoAlerta(EventoRecebido e)
    {
        try { using var d = JsonDocument.Parse(e.PayloadJson); return d.RootElement.TryGetProperty("data", out var v) && DateOnly.TryParse(v.GetString(), out var dia) ? dia : null; }
        catch (JsonException) { return null; }
    }

    private static string Cortar(string s, int max) => s.Length > max ? s[..max] : s;

    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, SemaphoreSlim> Bloqueios = new();

    private static async Task<IDisposable> BloquearAsync(string chave, CancellationToken ct)
    {
        var s = Bloqueios.GetOrAdd(chave, _ => new SemaphoreSlim(1, 1));
        await s.WaitAsync(ct);
        return new Libertar(s);
    }

    private sealed class Libertar(SemaphoreSlim s) : IDisposable
    {
        private int _feito;
        public void Dispose() { if (Interlocked.Exchange(ref _feito, 1) == 0) s.Release(); }
    }

    public async Task<EventoSinistroResponse> GetAsync(Guid id, CancellationToken ct) => await ToResponseAsync(await ObterAsync(id, ct), ct);

    public async Task<IReadOnlyList<EventoSinistroResponse>> ListAsync(Guid? apoliceId, EstadoEventoSinistro? estado, int limit, CancellationToken ct)
    {
        var r = new List<EventoSinistroResponse>();
        foreach (var e in await repository.ListAsync(apoliceId, estado, limit, ct)) r.Add(await ToResponseAsync(e, ct));
        return r;
    }

    public async Task<IReadOnlyList<PedidoDuplicadoResponse>> ListDuplicadosAsync(int limit, CancellationToken ct)
    {
        var r = new List<PedidoDuplicadoResponse>();
        foreach (var d in await repository.ListDuplicadosAsync(Math.Clamp(limit, 1, 500), ct))
            r.Add(new(d.Id, d.EventoSinistroId, (await repository.GetByIdAsync(d.EventoSinistroId, ct))?.Referencia, d.ApoliceId,
                (await apoliceRepository.GetByIdAsync(d.ApoliceId, ct))?.Numero ?? "", d.Chave, d.PedidoPor, d.RecebidoEm));
        return r;
    }

    public async Task<IReadOnlyList<RiscoBaseResponse>> ListRiscoBaseAsync(int limit, CancellationToken ct)
    {
        var r = new List<RiscoBaseResponse>();
        foreach (var e in await repository.ListRiscoBaseAsync(Math.Clamp(limit, 1, 500), ct))
            r.Add(new(e.Id, e.Referencia, e.ApoliceId, (await apoliceRepository.GetByIdAsync(e.ApoliceId, ct))?.Numero ?? "", e.Campanha, e.IndicePct,
                LimiteEvento.Entradas(e)?.Niveis.FirstOrDefault(n => n.Tipo == e.Tipo && n.Grau == e.Nivel)?.Nome, e.AlertaRiscoBase!, e.CreatedAt));
        return r;
    }

    public async Task<RecalculoEventoResponse> RecalcularAsync(Guid id, CancellationToken ct)
    {
        var e = await ObterAsync(id, ct);
        // Tudo vem da evidência gravada: somam-se outra vez os dias da série, refaz-se o hash e volta-se a calcular.
        var entradas = Ler<EntradasSinistro>(e.EntradasJson) ?? throw new DomainException("Entradas do cálculo em falta.");
        var evidencia = Ler<EvidenciaIndice>(e.EvidenciaJson) is { Dias: not null } ev ? ev : null;
        // Em contingência a chuva veio da fonte de confirmação, expressa na normal da apólice.
        var somada = evidencia is null ? e.ChuvaMm : SerieIndice.Acumulado(evidencia.Dias);
        if (evidencia is not null && somada != e.ChuvaMm && SerieIndice.IndiceConfirmacao(evidencia.Dias, evidencia.NormalConfirmacaoMm) is { } ic
            && entradas.Verificacoes?.ProblemaFonte is not null && entradas.ConfirmacaoIndicePct is null)
            somada = Arredondamento.MmGuardado(ic * entradas.NormalMm / 100m);
        var res = SinistroCalculator.Avaliar(entradas with { ChuvaMm = somada });
        var hash = evidencia?.Hash();
        return new RecalculoEventoResponse(e.Id, e.ValorCalculado, res.Valor, res.Valor == e.ValorCalculado && somada == e.ChuvaMm && hash == e.HashDados, res.Estado, res.Passos)
            { IndicePct = res.IndicePct, HashGravado = e.HashDados, HashRecalculado = hash };
    }

    public async Task<EventoSinistroResponse> DecidirAsync(Guid id, DecisaoEventoRequest request, CancellationToken ct)
    {
        var e = await ObterAsync(id, ct);
        using var bloqueio = await BloquearAsync(e.ApoliceId.ToString("N"), ct);
        var motivo = request.Motivo?.Trim() ?? "";
        if (motivo.Length < 5)
            throw new ValidacaoException(MotivoObrigatorio, "motivo", "Explique a decisão (pelo menos 5 caracteres).");
        if (e.Estado is not (EstadoEventoSinistro.EmRevisao or EstadoEventoSinistro.Confirmado))
            throw new ConflitoException(EstadoInvalido, $"O evento está {e.Estado.GetDescription()}: só se decide Em revisão ou Confirmado.");

        var antes = e.Estado;
        if (request.Aprovar)
        {
            if (e.Nivel is null) throw new ConflitoException(SemValor, "Este caso não atingiu nenhum nível: não há indemnização para aprovar. Rejeite-o para confirmar \"sem evento\".");
            // Enquanto esperava pode ter sido pago outro nível: o desconto refaz-se agora e fica na evidência.
            if (Ler<EntradasSinistro>(e.EntradasJson) is { Verificacoes: not null } entradas)
            {
                var pago = await repository.JaPagoAsync(e.ApoliceId, ct);
                entradas = entradas with { JaPagoSeca = pago.Seca, JaPagoExcesso = pago.Excesso };
                var res = SinistroCalculator.Avaliar(entradas);
                if (res.Valor <= 0m) throw new ConflitoException(SemValor, "Não há valor a pagar: o capital ou este nível já foram pagos nesta campanha.");
                (e.ValorCalculado, e.EntradasJson) = (res.Valor, JsonSerializer.Serialize(entradas, Json));
                var dados = (Ler<List<string>>(e.PassosJson) ?? []).TakeWhile(x => !x.StartsWith("Índice =", StringComparison.Ordinal));
                e.PassosJson = JsonSerializer.Serialize(dados.Concat(res.Passos), Json);
            }
        }
        e.Estado = request.Aprovar ? EstadoEventoSinistro.Aprovado : EstadoEventoSinistro.Rejeitado;
        await repository.AddDecisaoAsync(new DecisaoOperador
        {
            EventoSinistroId = e.Id, Aprovar = request.Aprovar, Motivo = motivo, Operador = SeparacaoFuncoes.Pessoa(actor)?.Nome ?? actor.Nome,
            EstadoAntes = antes, EstadoDepois = e.Estado, DecididoEm = clock.AgoraUtc
        }, ct);
        await auditoria.RegistarAsync(AccoesAuditoria.DecidirEventoSinistro, EntidadesAuditoria.EventoSinistro, e.Id,
            $"Estado: {antes} → {e.Estado}. Motivo: {motivo}", ct);
        if (pagamentos is not null) await pagamentos.AoAvaliarAsync(e, true, ct);
        if (e.Estado == EstadoEventoSinistro.Aprovado && await apoliceRepository.GetByIdAsync(e.ApoliceId, ct) is { } apolice)
            await NotificarAprovadoAsync(apolice, e, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return await ToResponseAsync(e, ct);
    }

    public async Task<EventoSinistroResponse> PagarSimuladoAsync(Guid id, CancellationToken ct)
    {
        var e = await ObterAsync(id, ct);
        if (e.Estado == EstadoEventoSinistro.Pago || e.OrdemPagamentoEm is not null) return await ToResponseAsync(e, ct);
        if (e.Estado != EstadoEventoSinistro.Aprovado)
            throw new ConflitoException(EstadoInvalido, $"Só se paga um evento Aprovado (este está {e.Estado.GetDescription()}).");
        if (await apoliceRepository.GetByIdAsync(e.ApoliceId, ct) is { } ap && (await AgricultorAsync(ap, ct))?.ContaValidadaEm is null)
            throw new ConflitoException(SemConta, "O cliente ainda não tem uma conta de pagamento validada (IBAN ou Multicaixa Express).");
        e.OrdemPagamentoEm = clock.AgoraUtc;
        e.ReferenciaPagamento = $"SIM-IND-{Guid.NewGuid():N}"[..20].ToUpperInvariant();
        if (pagamentos is not null) await pagamentos.AoEnviarAsync(e, ct); // separação de funções se ainda não estava autorizado
        await auditoria.RegistarAsync(AccoesAuditoria.PagarEventoSinistro, EntidadesAuditoria.EventoSinistro, e.Id,
            $"Estado: {EstadoEventoSinistro.Aprovado} → {EstadoEventoSinistro.Aprovado} (ordem de pagamento {e.ReferenciaPagamento} emitida, simulação; ainda não recebido).", ct);
        await unitOfWork.SaveChangesAsync(ct);
        return await ToResponseAsync(e, ct);
    }

    public async Task<EventoSinistroResponse> ConfirmarPagamentoSimuladoAsync(Guid id, CancellationToken ct)
    {
        var e = await ObterAsync(id, ct);
        if (e.Estado == EstadoEventoSinistro.Pago) return await ToResponseAsync(e, ct);
        if (e.Estado != EstadoEventoSinistro.Aprovado || e.OrdemPagamentoEm is null)
            throw new ConflitoException(EstadoInvalido, "Emita primeiro a ordem de pagamento de um evento Aprovado.");
        e.Estado = EstadoEventoSinistro.Pago;
        e.PagoEm = clock.AgoraUtc;
        if (pagamentos is not null) await pagamentos.AoReceberAsync(e, ct);
        await auditoria.RegistarAsync(AccoesAuditoria.PagarEventoSinistro, EntidadesAuditoria.EventoSinistro, e.Id,
            $"Estado: {EstadoEventoSinistro.Aprovado} → {EstadoEventoSinistro.Pago}. Pagamento recebido (simulação), referência {e.ReferenciaPagamento}.", ct);
        if (await apoliceRepository.GetByIdAsync(e.ApoliceId, ct) is { } apolice)
            await AvisarAsync(apolice, e, TipoNotificacao.Indemnizacao, "Pagamento recebido",
                $"O pagamento da indemnização da apólice {apolice.Numero} foi recebido. Veja o valor e a explicação na sua apólice.", ct);
        await unitOfWork.SaveChangesAsync(ct);
        return await ToResponseAsync(e, ct);
    }

    private static readonly EstadoEventoSinistro[] EstadosPendentes =
        [EstadoEventoSinistro.Avaliacao, EstadoEventoSinistro.Confirmado, EstadoEventoSinistro.EmRevisao, EstadoEventoSinistro.Aprovado, EstadoEventoSinistro.Suspenso];

    public async Task<MonitorizacaoResponse> MonitorizarAsync(CancellationToken ct)
    {
        var hoje = clock.Hoje;
        var janelas = new List<JanelaMonitorizadaResponse>();
        foreach (var a in (await apoliceRepository.ListAsync(null, ct)).Where(a => a.Estado == EstadoApolice.Activa))
        {
            if (a.PeriodoInicio is not { } inicio || a.PeriodoFim is not { } fim) continue; // anterior ao Anexo A
            var estado = hoje < inicio ? "PorAbrir" : hoje <= fim ? "Aberta" : "Fechada";
            var temEvento = (await repository.ListAsync(a.Id, null, 1, ct)).Count > 0;
            janelas.Add(new JanelaMonitorizadaResponse(a.Id, a.Numero, inicio, fim, estado, Math.Max(0, fim.DayNumber - hoje.DayNumber), temEvento));
        }
        var pendentes = new List<EventoSinistro>();
        foreach (var estado in EstadosPendentes) pendentes.AddRange(await repository.ListAsync(null, estado, 500, ct));
        var resp = new List<EventoSinistroResponse>();
        foreach (var e in pendentes.OrderBy(e => e.CreatedAt)) resp.Add(await ToResponseAsync(e, ct));
        return new MonitorizacaoResponse(hoje, janelas.OrderBy(j => j.JanelaFim).ToList(),
            EstadosPendentes.ToDictionary(s => s, s => pendentes.Count(e => e.Estado == s)), resp);
    }

    /// <summary>Um evento da demonstração numa apólice real leva [DEMO] no título (nas apólices DEMO já o põe o serviço de notificações).</summary>
    private Task<bool> AvisarAsync(Apolice apolice, EventoSinistro e, TipoNotificacao tipo, string titulo, string mensagem, CancellationToken ct) =>
        notificacaoService.NotificarAsync(apolice, tipo, MarcaDemo.EhEvento(e.Referencia) && !MarcaDemo.EhApolice(apolice.Numero) ? $"{MarcaDemo.Aviso} {titulo}" : titulo, mensagem, ct);

    private async Task NotificarAsync(Apolice apolice, EventoSinistro e, ResultadoSinistro r, CondicoesApolice c, CancellationToken ct)
    {
        if (e.Estado == EstadoEventoSinistro.Aprovado) await NotificarAprovadoAsync(apolice, e, ct);
        else if (e.Estado == EstadoEventoSinistro.Rejeitado)
            await AvisarAsync(apolice, e, TipoNotificacao.SemIndemnizacao, $"Campanha {c.Campanha} sem indemnização",
                $"Índice de chuva: {r.IndicePct:0.0} % da normal. Regra: nenhum limite da apólice {apolice.Numero} foi passado. Por isso não há indemnização.", ct);
        else
            await AvisarAsync(apolice, e, TipoNotificacao.Indemnizacao, $"{(r.NivelNome is null ? "Campanha" : r.NivelNome)} em análise",
                $"Índice de chuva: {r.IndicePct:0.0} % da normal ({r.NivelNome ?? "sem evento"}). Uma pessoa da NOSSA vai confirmar os dados da apólice {apolice.Numero} antes da decisão.", ct);
    }

    /// <summary>O título não leva montantes (aparece na pré-visualização); a mensagem leva o índice, o nível, a regra e o valor (A.6).</summary>
    private async Task NotificarAprovadoAsync(Apolice apolice, EventoSinistro e, CancellationToken ct)
    {
        var prazo = (await LeitorParametros.NaDataAsync(parametroRepository, [CodigosParametros.PagamentoPrazoDiasUteis], apolice.CreatedAt, clock.Hoje, ct))[CodigosParametros.PagamentoPrazoDiasUteis].Valor;
        var tabela = LimiteEvento.Entradas(e)?.Niveis;
        var nome = tabela?.FirstOrDefault(n => n.Tipo == e.Tipo && n.Grau == e.Nivel)?.Nome ?? "Evento";
        await AvisarAsync(apolice, e, TipoNotificacao.Indemnizacao, $"{nome}: indemnização aprovada",
            $"Índice de chuva: {e.IndicePct:0.0} % da normal. Nível: {nome.ToLowerInvariant()}. Regra: {LimiteEvento.Calcular(e).Regra} " +
            $"Valor a receber: {e.ValorCalculado.ToValor()} Kz{(Ler<EntradasSinistro>(e.EntradasJson) is { } x && (e.Tipo == TipoEventoIndice.Excesso ? x.JaPagoExcesso : x.JaPagoSeca) is > 0 and var ja ? $", já descontados {ja.ToValor()} Kz pagos antes" : "")}. " +
            $"O pagamento demora até {prazo:0} dias úteis (simulação).", ct);
    }

    private static T? Ler<T>(string json) where T : class
    {
        try { return JsonSerializer.Deserialize<T>(json, Json); }
        catch (JsonException) { return null; }
    }

    private async Task<EventoSinistro> ObterAsync(Guid id, CancellationToken ct) =>
        await repository.GetByIdAsync(id, ct) ?? throw new NotFoundException("Evento não encontrado.");

    private async Task<EventoSinistroResponse> ToResponseAsync(EventoSinistro e, CancellationToken ct)
    {
        var decisoes = (await repository.ListDecisoesAsync(e.Id, ct))
            .Select(d => new DecisaoOperadorResponse(d.Aprovar, d.Motivo, d.Operador, d.EstadoAntes, d.EstadoDepois, d.DecididoEm)).ToList();
        var entradas = LimiteEvento.Entradas(e);
        var res = entradas?.Verificacoes is null ? null : SinistroCalculator.Avaliar(entradas);
        var evidencia = Ler<EvidenciaIndice>(e.EvidenciaJson) is { Dias: not null } ev ? ev : null;
        return new EventoSinistroResponse(e.Id, e.ApoliceId, e.JanelaInicio, e.JanelaFim, e.VersaoRegra, e.ChaveIdempotencia, e.Estado,
            e.Estado.GetDescription(), e.Fonte, e.FonteVersao, e.MedidoEm, e.ChuvaMm, e.NormalMm, e.Nivel, e.ValorCalculado, e.Limitrofe,
            JsonSerializer.Deserialize<List<string>>(e.PassosJson, Json) ?? [], JsonSerializer.Deserialize<List<string>>(e.MotivosJson, Json) ?? [],
            decisoes, e.PagoEm, e.ReferenciaPagamento)
        {
            OrdemPagamentoEm = e.OrdemPagamentoEm, OrigemDados = e.OrigemDados, Referencia = e.Referencia,
            Campanha = e.Campanha, Tipo = e.Tipo, NivelNome = res?.NivelNome, Consenso = e.Consenso, Condicoes = res?.Condicoes ?? [], JaPago = res?.JaPago ?? 0m,
            Fontes = res is null ? [] : [new("Principal", e.Fonte, res.IndicePct, res.NivelNome),
                new("Comparação", entradas!.FonteConfirmacao ?? "Indisponível", entradas.ConfirmacaoIndicePct is { } c ? Arredondamento.Mm(c) : null,
                    entradas.ConfirmacaoIndicePct is { } c2 ? new TabelaIndice(entradas.Niveis).Avaliar(c2)?.Nome : null)],
            Qualidade = evidencia is null ? null : SerieIndice.Qualidade(evidencia.Dias, await series.RegrasAsync(ct)),
            HashDados = e.HashDados, ExtraidoEm = e.ExtraidoEm, AlertaRiscoBase = e.AlertaRiscoBase, SinalGgpn = entradas?.Verificacoes?.Sinal,
            PrazoPagamento = pagamentos is null ? null : await pagamentos.PrazoAsync(e.Id, ct),
            IndicePct = e.NormalMm > 0 ? Arredondamento.Mm(e.ChuvaMm / e.NormalMm * 100m) : null, Regra = LimiteEvento.Calcular(e).Regra,
            ProximasAccoes = accoes?.DoEventoSinistro(e.Id, e.Estado, e.OrdemPagamentoEm is not null) ?? []
        };
    }
}
