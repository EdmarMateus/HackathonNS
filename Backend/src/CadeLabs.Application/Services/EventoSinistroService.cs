using CadeLabs.Application.Seguranca;
using System.Text.Json;
using CadeLabs.Application.Auditoria;
using CadeLabs.Application.Calculators;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Parametros;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;
using CadeLabs.Domain.Regras;

namespace CadeLabs.Application.Services;

/// <summary>
/// Sinistro (P6): gera o evento de uma janela (idempotente), calcula com SinistroCalculator e guarda as entradas; o Operador decide
/// os que ficam em revisão ou acima do limiar; pagamento simulado só de Aprovado. Cada mudança de estado vai à auditoria.
/// Os níveis vêm da fotografia da apólice (SnapshotRegras); a margem, a tolerância e o limiar vêm dos parâmetros em vigor.
/// </summary>
public class EventoSinistroService(
    IEventoSinistroRepository repository,
    IApoliceRepository apoliceRepository,
    IProdutoSeguroRepository produtoRepository,
    IParametroActuarialRepository parametroRepository,
    INotificacaoService notificacaoService,
    IAuditoriaService auditoria,
    IActorContext actor,
    IClock clock,
    IUnitOfWork unitOfWork,
    IParametroActuarialService? parametrosActuariais = null,
    IChuvaJanelaService? chuvaJanela = null,
    IAccoesDisponiveis? accoes = null,
    IPagamentoIndemnizacaoRegisto? pagamentos = null) : IEventoSinistroService
{
    public const string EstadoInvalido = "EVENTO_ESTADO_INVALIDO";
    public const string MotivoObrigatorio = "DECISAO_SEM_MOTIVO";
    public const string ApoliceNaoActiva = "APOLICE_NAO_ACTIVA";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public async Task<EventoSinistroResponse> GerarAsync(GerarEventoRequest r, CancellationToken ct)
    {
        var apolice = await apoliceRepository.GetByIdAsync(r.ApoliceId, ct) ?? throw new NotFoundException("Apólice não encontrada.");
        if (apolice.Estado is not (EstadoApolice.Activa or EstadoApolice.Encerrada))
            throw new ConflitoException(ApoliceNaoActiva, $"A apólice {apolice.Numero} está {apolice.Estado.GetDescription()}: não gera eventos.");
        if (r.JanelaFim < r.JanelaInicio)
            throw new ValidacaoException(JanelaObservacao.Invalida, "janelaFim", "O fim da janela é anterior ao início.");
        JanelaObservacao.Criar(0, PeriodoObservacao.Dias(r.JanelaInicio, r.JanelaFim));
        if (r.ChuvaMm.HasValue != r.NormalMm.HasValue)
            throw new ValidacaoException("CHUVA_INVALIDA", r.ChuvaMm.HasValue ? "normalMm" : "chuvaMm",
                "Indique a chuva e a normal (demonstração) ou nenhuma das duas (lidas das pêntadas e da climatologia).");
        if (r.ChuvaMm < 0 || r.NormalMm <= 0)
            throw new ValidacaoException("CHUVA_INVALIDA", "chuvaMm", "A chuva não pode ser negativa e a normal tem de ser positiva.");

        var snapshot = SnapshotRegras.Ler(apolice.SnapshotRegrasJson);
        var produto = (snapshot.ProdutoId ?? apolice.ProdutoId) is { } pid ? await produtoRepository.GetByIdAsync(pid, ct) : null;
        var versaoRegra = snapshot.ProdutoVersao ?? produto?.Versao ?? 1;
        var chave = $"{apolice.Id:N}:{r.JanelaInicio:yyyyMMdd}-{r.JanelaFim:yyyyMMdd}:v{versaoRegra}";
        // Fecho dos dados (D11 b): um evento por apólice e janela, mesmo com pedidos simultâneos (bloqueio por chave neste
        // processo; entre processos, o índice único de ChaveIdempotencia).
        using var bloqueio = await BloquearAsync(chave, ct);
        if (await repository.GetByChaveAsync(chave, ct) is { } existente)
            return await ToResponseAsync(existente, ct) with { Duplicado = true };

        // Chuva e normal: as do pedido (manual, demonstração) ou as das pêntadas, da climatologia e do consenso.
        ChuvaJanela? lida = null;
        if (r.ChuvaMm is null)
            lida = await (chuvaJanela ?? throw new ValidacaoException(ChuvaJanelaService.SemDados, "chuvaMm",
                    "Sem leitor de pêntadas configurado: indique a chuva e a normal."))
                .LerAsync(apolice, r.JanelaInicio, r.JanelaFim, ct);
        decimal chuva = lida?.ChuvaMm ?? r.ChuvaMm!.Value, normal = lida?.NormalMm ?? r.NormalMm!.Value;
        var consenso = lida?.Consenso ?? r.Consenso;
        var confirmacao = lida is null ? r.ChuvaConfirmacaoMm : lida.ConfirmacaoMm;
        var origem = lida is null ? OrigensDadosEvento.Manual : OrigensDadosEvento.Pentadas;
        var fonte = lida?.Fonte ?? (string.IsNullOrWhiteSpace(r.Fonte) ? OrigensDadosEvento.Manual : r.Fonte.Trim());
        var evidencia = lida?.Evidencia ?? ["Dados: chuva e normal indicadas no pedido (manual, demonstração)."];

        var excesso = produto?.Risco == RiscoCoberto.ExcessoChuva;
        var hoje = clock.Hoje;
        var p = await LeitorParametros.ObterAsync(parametroRepository,
            [CodigosParametros.MargemErroFonteMm, CodigosParametros.FontesToleranciaMm, CodigosParametros.AprovacaoAutomaticaLimiarAoa], hoje, ct);
        var niveis = excesso ? [] : await NiveisAsync(snapshot, hoje, ct);
        var regraExcesso = excesso ? await ExcessoAsync(snapshot, hoje, ct) : null;
        var entradas = new EntradasSinistro(apolice.Capital, await repository.ComprometidoAsync(apolice.Id, ct), chuva, confirmacao,
            normal, niveis, p[CodigosParametros.MargemErroFonteMm].Valor, p[CodigosParametros.FontesToleranciaMm].Valor,
            p[CodigosParametros.AprovacaoAutomaticaLimiarAoa].Valor, consenso, r.JanelaFim < hoje, r.MotivoSuspensao ?? lida?.MotivoSuspensao, regraExcesso);
        var res = SinistroCalculator.Avaliar(entradas);
        // A8: o consenso guardado (filtros e painéis) reflecte a divergência que o cálculo detecta pela fonte de confirmação.
        var consensoGuardado = consenso == EstadoConsensoJanela.Concordante && confirmacao is { } cf
                               && Math.Abs(cf - chuva) > p[CodigosParametros.FontesToleranciaMm].Valor
            ? EstadoConsensoJanela.Divergente : consenso;

        var evento = new EventoSinistro
        {
            ApoliceId = apolice.Id, JanelaInicio = r.JanelaInicio, JanelaFim = r.JanelaFim, VersaoRegra = versaoRegra, ChaveIdempotencia = chave,
            Estado = res.Estado, Fonte = fonte, FonteVersao = lida is null ? r.FonteVersao : lida.LocalCodigo,
            MedidoEm = lida is null ? r.MedidoEm : r.JanelaFim, OrigemDados = origem, ChuvaMm = chuva, NormalMm = normal,
            Nivel = res.Nivel, ValorCalculado = res.Valor, Limitrofe = res.Limitrofe, Consenso = consensoGuardado,
            EntradasJson = JsonSerializer.Serialize(entradas, Json), PassosJson = JsonSerializer.Serialize(evidencia.Concat(res.Passos), Json),
            MotivosJson = JsonSerializer.Serialize(res.Motivos, Json)
        };
        await repository.AddAsync(evento, ct);
        if (pagamentos is not null) await pagamentos.AoAvaliarAsync(evento, false, ct); // A7: PAY-… nasce com o evento aprovado
        IReadOnlyList<string> avisos = [];
        if (parametrosActuariais is not null)
            avisos = await parametrosActuariais.RegistarUsoAsync(TipoEntidadeParametro.Evento, evento.Id,
                await parametrosActuariais.EmVigorAsync(excesso ? [.. CodigosParametros.Evento, .. CodigosParametros.Excesso] : CodigosParametros.Evento, ct), null, ct);
        await auditoria.RegistarAsync(AccoesAuditoria.GerarEventoSinistro, EntidadesAuditoria.EventoSinistro, evento.Id,
            $"Estado: — → {evento.Estado}. Apólice {apolice.Numero}, janela {r.JanelaInicio:yyyy-MM-dd} a {r.JanelaFim:yyyy-MM-dd}, " +
            $"chuva {Arredondamento.Mm(chuva):0.0} mm ({origem}), nível {res.Nivel?.ToString() ?? "—"}, valor calculado {res.Valor.ToValor()} AOA. {string.Join(" ", res.Motivos)}", ct);
        if (evento.Estado == EstadoEventoSinistro.Aprovado)
            await NotificarConfirmadoAsync(apolice, produto?.Risco, ct);
        try { await unitOfWork.SaveChangesAsync(ct); }
        catch (ChaveDuplicadaException)
        {
            if (await repository.GetByChaveAsync(chave, ct) is { } outro) return await ToResponseAsync(outro, ct) with { Duplicado = true };
            throw;
        }
        return await ToResponseAsync(evento, ct) with { Avisos = avisos };
    }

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

    public async Task<RecalculoEventoResponse> RecalcularAsync(Guid id, CancellationToken ct)
    {
        var e = await ObterAsync(id, ct);
        var entradas = JsonSerializer.Deserialize<EntradasSinistro>(e.EntradasJson, Json)
            ?? throw new DomainException("Entradas do cálculo em falta.");
        var res = SinistroCalculator.Avaliar(entradas);
        return new RecalculoEventoResponse(e.Id, e.ValorCalculado, res.Valor, res.Valor == e.ValorCalculado, res.Estado, res.Passos);
    }

    public async Task<EventoSinistroResponse> DecidirAsync(Guid id, DecisaoEventoRequest request, CancellationToken ct)
    {
        var e = await ObterAsync(id, ct);
        var motivo = request.Motivo?.Trim() ?? "";
        if (motivo.Length < 5)
            throw new ValidacaoException(MotivoObrigatorio, "motivo", "Explique a decisão (pelo menos 5 caracteres).");
        if (e.Estado is not (EstadoEventoSinistro.EmRevisao or EstadoEventoSinistro.Confirmado))
            throw new ConflitoException(EstadoInvalido, $"O evento está {e.Estado.GetDescription()}: só se decide Em revisão ou Confirmado.");

        var antes = e.Estado;
        e.Estado = request.Aprovar ? EstadoEventoSinistro.Aprovado : EstadoEventoSinistro.Rejeitado;
        await repository.AddDecisaoAsync(new DecisaoOperador
        {
            EventoSinistroId = e.Id, Aprovar = request.Aprovar, Motivo = motivo, Operador = actor.Nome,
            EstadoAntes = antes, EstadoDepois = e.Estado, DecididoEm = clock.AgoraUtc
        }, ct);
        await auditoria.RegistarAsync(AccoesAuditoria.DecidirEventoSinistro, EntidadesAuditoria.EventoSinistro, e.Id,
            $"Estado: {antes} → {e.Estado}. Motivo: {motivo}", ct);
        if (pagamentos is not null) await pagamentos.AoAvaliarAsync(e, true, ct);
        if (e.Estado == EstadoEventoSinistro.Aprovado && await apoliceRepository.GetByIdAsync(e.ApoliceId, ct) is { } apolice)
            await NotificarConfirmadoAsync(apolice,
                apolice.ProdutoId is { } prod ? (await produtoRepository.GetByIdAsync(prod, ct))?.Risco : null, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return await ToResponseAsync(e, ct);
    }

    public async Task<EventoSinistroResponse> PagarSimuladoAsync(Guid id, CancellationToken ct)
    {
        var e = await ObterAsync(id, ct);
        if (e.Estado == EstadoEventoSinistro.Pago || e.OrdemPagamentoEm is not null) return await ToResponseAsync(e, ct);
        if (e.Estado != EstadoEventoSinistro.Aprovado)
            throw new ConflitoException(EstadoInvalido, $"Só se paga um evento Aprovado (este está {e.Estado.GetDescription()}).");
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
            await notificacaoService.NotificarAsync(apolice, TipoNotificacao.Indemnizacao, "Pagamento recebido",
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
            var produto = a.ProdutoId is { } pid ? await produtoRepository.GetByIdAsync(pid, ct) : null;
            if (produto is null || produto.Fases.Count == 0) continue;
            var inicio = a.DataSementeira.AddDays(produto.Fases.Min(f => f.DiaInicio));
            var fim = a.DataSementeira.AddDays(produto.Fases.Max(f => f.DiaFim));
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

    /// <summary>Níveis da fotografia da apólice; se a apólice for antiga (sem fotografia), os parâmetros em vigor.</summary>
    private async Task<IReadOnlyList<NivelSeveridade>> NiveisAsync(SnapshotRegras snapshot, DateOnly hoje, CancellationToken ct)
    {
        var codigos = CodigosParametros.Niveis.SelectMany(n => new[]
            { CodigosParametros.NivelLimitePctNormal(n), CodigosParametros.NivelCapitalPct(n), CodigosParametros.NivelProbabilidadePct(n) }).ToList();
        var foto = snapshot.Parametros.ToDictionary(x => x.Codigo, x => x.Valor, StringComparer.OrdinalIgnoreCase);
        IReadOnlyDictionary<string, decimal> v = codigos.All(foto.ContainsKey)
            ? foto
            : (await LeitorParametros.ObterAsync(parametroRepository, codigos, hoje, ct)).ToDictionary(x => x.Key, x => x.Value.Valor);
        return CodigosParametros.Niveis.Select(n => new NivelSeveridade(n, v[CodigosParametros.NivelLimitePctNormal(n)],
            v[CodigosParametros.NivelCapitalPct(n)], v[CodigosParametros.NivelProbabilidadePct(n)])).ToList();
    }

    /// <summary>Gatilho e saída do excesso: da fotografia da apólice; se faltarem lá, os parâmetros em vigor (ou PARAMETRO_EM_FALTA).</summary>
    private async Task<RegraExcesso> ExcessoAsync(SnapshotRegras snapshot, DateOnly hoje, CancellationToken ct)
    {
        var foto = snapshot.Parametros.ToDictionary(x => x.Codigo, x => x.Valor, StringComparer.OrdinalIgnoreCase);
        IReadOnlyDictionary<string, decimal> v = CodigosParametros.Excesso.All(foto.ContainsKey)
            ? foto
            : (await LeitorParametros.ObterAsync(parametroRepository, CodigosParametros.Excesso, hoje, ct)).ToDictionary(x => x.Key, x => x.Value.Valor);
        return new RegraExcesso(v[CodigosParametros.ExcessoGatilhoPctNormal], v[CodigosParametros.ExcessoSaidaPctNormal]);
    }

    /// <summary>Sem montantes no título (a pré-visualização da notificação).</summary>
    private Task<bool> NotificarConfirmadoAsync(Apolice apolice, RiscoCoberto? risco, CancellationToken ct)
    {
        var (titulo, oque) = risco == RiscoCoberto.ExcessoChuva ? ("Excesso de chuva confirmado", "O excesso de chuva") : ("Evento de seca confirmado", "A seca");
        return notificacaoService.NotificarAsync(apolice, TipoNotificacao.Indemnizacao, titulo,
            $"{oque} na sua apólice {apolice.Numero} foi confirmad{(risco == RiscoCoberto.ExcessoChuva ? "o" : "a")} e a indemnização aprovada. " +
            "Veja o valor e a explicação na sua apólice.", ct);
    }

    private async Task<EventoSinistro> ObterAsync(Guid id, CancellationToken ct) =>
        await repository.GetByIdAsync(id, ct) ?? throw new NotFoundException("Evento não encontrado.");

    private async Task<EventoSinistroResponse> ToResponseAsync(EventoSinistro e, CancellationToken ct)
    {
        var decisoes = (await repository.ListDecisoesAsync(e.Id, ct))
            .Select(d => new DecisaoOperadorResponse(d.Aprovar, d.Motivo, d.Operador, d.EstadoAntes, d.EstadoDepois, d.DecididoEm)).ToList();
        return new EventoSinistroResponse(e.Id, e.ApoliceId, e.JanelaInicio, e.JanelaFim, e.VersaoRegra, e.ChaveIdempotencia, e.Estado,
            e.Estado.GetDescription(), e.Fonte, e.FonteVersao, e.MedidoEm, e.ChuvaMm, e.NormalMm, e.Nivel, e.ValorCalculado, e.Limitrofe,
            JsonSerializer.Deserialize<List<string>>(e.PassosJson, Json) ?? [], JsonSerializer.Deserialize<List<string>>(e.MotivosJson, Json) ?? [],
            decisoes, e.PagoEm, e.ReferenciaPagamento)
        {
            OrdemPagamentoEm = e.OrdemPagamentoEm, OrigemDados = e.OrigemDados, Referencia = e.Referencia,
            ProximasAccoes = accoes?.DoEventoSinistro(e.Id, e.Estado, e.OrdemPagamentoEm is not null) ?? []
        };
    }
}
