using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Parametros;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;

namespace CadeLabs.Application.Services;

public interface IEcrasService
{
    Task<EcraApoliceResponse> ApoliceAsync(Guid id, CancellationToken ct);
    Task<EcraPainelGestorResponse> PainelGestorAsync(CancellationToken ct);
}

/// <summary>
/// Ecrãs agregados (fecho T7). Reutiliza os services de cada recurso, por isso herda as mesmas regras: autorização por objecto
/// (apólice alheia → 404), mascaramento e proximasAccoes. Secções que o perfil não pode ver ficam nulas.
/// </summary>
public class EcrasService(
    IApoliceService apolices,
    IApoliceRepository apoliceRepository,
    IPropostaService propostas,
    IParcelaService parcelas,
    IFazendaService fazendas,
    IEventoSinistroService eventos,
    IIndemnizacaoService indemnizacoes,
    IExplicacaoService explicacao,
    IPainelService painel,
    ICoberturaService cobertura,
    IParametroActuarialService parametros,
    IMissaoService missoes,
    IActorContext actor,
    IQualidadeDadosService? qualidade = null,
    IParametroActuarialRepository? parametroRepository = null) : IEcrasService
{
    private const int LimiteEventos = 100;

    public async Task<EcraApoliceResponse> ApoliceAsync(Guid id, CancellationToken ct)
    {
        var apolice = await apolices.GetByIdAsync(id, ct); // 404 se não existir ou for de outro agricultor
        var entidade = await apoliceRepository.GetByIdAsync(id, ct) ?? throw new NotFoundException("Apólice não encontrada.");
        var proposta = entidade.PropostaId is { } pid ? await propostas.GetAsync(pid, ct) : null;
        var parcela = await parcelas.GetByIdAsync(apolice.ParcelaId, ct);
        var fazenda = await fazendas.GetByIdAsync(parcela.FazendaId, ct);
        var carteira = actor.Perfil.EhFuncionarioNossa();
        var listaEventos = carteira ? await eventos.ListAsync(id, null, LimiteEventos, ct) : null;
        var listaIndemnizacoes = carteira ? await indemnizacoes.ListAsync(null, id, null, ct) : null;
        DecisaoResponse? resumo = null;
        try { resumo = (await explicacao.GetAsync(id, ct)).Decisao; }
        catch (DomainException) { /* sem explicação ainda (ex.: apólice antiga sem fotografia): o ecrã mostra o resto */ }
        return new EcraApoliceResponse(apolice, proposta, parcela, fazenda,
            new PagamentosApoliceResponse(proposta?.Pagamento, listaIndemnizacoes), listaEventos, resumo,
            [.. apolice.Avisos, .. proposta?.Avisos ?? []], apolice.ProximasAccoes);
    }

    public async Task<EcraPainelGestorResponse> PainelGestorAsync(CancellationToken ct)
    {
        var monitorizacao = await eventos.MonitorizarAsync(ct);
        var abertas = (await missoes.ListAsync(null, EstadoMissao.Atribuida, null, null, ct))
            .Concat(await missoes.ListAsync(null, EstadoMissao.EmCurso, null, null, ct)).OrderBy(m => m.DataLimite).ToList();
        // Fecho dos dados (D11 d): exposição e alertas.
        var activas = (await apoliceRepository.ListAsync(null, ct)).Where(a => a.Estado == EstadoApolice.Activa).ToList();
        var pctMax = 100m;
        if (parametroRepository is not null && CodigosParametros.Niveis.Count > 0
            && await parametroRepository.GetByCodigoAsync(CodigosParametros.NivelCapitalPct(CodigosParametros.Niveis.Max()), ct) is { } p)
            pctMax = p.Valor;
        var pendentesValor = monitorizacao.Pendentes.Where(e => e.Estado is EstadoEventoSinistro.Confirmado or EstadoEventoSinistro.Aprovado or EstadoEventoSinistro.EmRevisao)
            .Sum(e => e.ValorCalculado);
        var semEvento = monitorizacao.Janelas.Count(j => j.EstadoJanela == "Fechada" && !j.TemEvento);
        var exposicao = new ExposicaoCarteiraResponse(activas.Count, activas.Sum(a => a.Capital), activas.Sum(a => a.PremioTotal),
            Calculators.Arredondamento.Aoa(activas.Sum(a => a.Capital) * pctMax / 100m), pendentesValor,
            monitorizacao.Janelas.Count(j => j.EstadoJanela == "Aberta"), semEvento);
        var alertas = new List<string>();
        if (qualidade is not null)
        {
            var q = await qualidade.ResumoAsync(ct);
            alertas.AddRange(q.Alertas);
            if (q.ConflitosPendentes > 0) alertas.Add($"CONFLITOS_EM_QUARENTENA: {q.ConflitosPendentes} valores por resolver (GET /qualidade/conflitos).");
        }
        var suspensos = monitorizacao.PendentesPorEstado.GetValueOrDefault(EstadoEventoSinistro.Suspenso);
        if (suspensos > 0) alertas.Add($"EVENTOS_SUSPENSOS: {suspensos} eventos sem ordem de pagamento por falta de dados mínimos.");
        if (semEvento > 0) alertas.Add($"JANELAS_SEM_EVENTO: {semEvento} janelas fechadas ainda sem evento (geração automática ou dados em falta).");
        return new EcraPainelGestorResponse(
            await painel.GetResumoAsync(ct),
            await painel.GetIndicadoresAsync(null, ct),
            await cobertura.ResumoAsync(ct),
            monitorizacao,
            monitorizacao.Pendentes.Where(e => e.Estado == EstadoEventoSinistro.EmRevisao).ToList(),
            await parametros.PendentesResumoAsync(ct),
            abertas,
            await parametros.AvisosAsync(CodigosParametros.Premio, ct)) { Exposicao = exposicao, Alertas = alertas };
    }
}
