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
    IActorContext actor) : IEcrasService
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
        return new EcraPainelGestorResponse(
            await painel.GetResumoAsync(ct),
            await painel.GetIndicadoresAsync(null, ct),
            await cobertura.ResumoAsync(ct),
            monitorizacao,
            monitorizacao.Pendentes.Where(e => e.Estado == EstadoEventoSinistro.EmRevisao).ToList(),
            await parametros.PendentesResumoAsync(ct),
            abertas,
            await parametros.AvisosAsync(CodigosParametros.Premio, ct));
    }
}
