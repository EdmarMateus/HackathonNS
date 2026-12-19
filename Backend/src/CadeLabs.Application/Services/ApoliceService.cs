using CadeLabs.Application.Seguranca;
using CadeLabs.Application.Auditoria;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Mappers;
using CadeLabs.Application.Notificacoes;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;

namespace CadeLabs.Application.Services;

public class ApoliceService(
    IApoliceRepository repository,
    IIndemnizacaoRepository indemnizacaoRepository,
    IIndemnizacaoService indemnizacaoService,
    IRiscoRepository riscos,
    IAuditoriaService auditoria,
    IActorContext actor,
    IClock clock,
    IUnitOfWork unitOfWork,
    IAcessoDadosService acesso,
    IAccoesDisponiveis? accoes = null) : IApoliceService
{
    public const string EndossoInvalido = "ENDOSSO_INVALIDO";

    public async Task<IReadOnlyList<EndossoResponse>> ListEndossosAsync(Guid id, CancellationToken ct)
    {
        await acesso.ExigirAsync(RecursoProtegido.Apolice, id, ct);
        return (await riscos.ListEndossosAsync(id, ct)).Select(ToResponse).ToList();
    }

    /// <summary>Uma apólice emitida não muda (A.4): a alteração fica registada num endosso, com motivo e na auditoria.</summary>
    public async Task<EndossoResponse> CriarEndossoAsync(Guid id, CriarEndossoRequest request, CancellationToken ct)
    {
        var apolice = await repository.GetByIdAsync(id, ct) ?? throw new NotFoundException("Apólice não encontrada.");
        var motivo = request.Motivo?.Trim() ?? "";
        if (motivo.Length is < 5 or > 1000)
            throw new ValidacaoException(EndossoInvalido, "motivo", "Explique o motivo do endosso (5 a 1000 caracteres).");
        if (request.Alteracoes is not { Count: > 0 } || request.Alteracoes.Any(a => string.IsNullOrWhiteSpace(a.Campo) || string.IsNullOrWhiteSpace(a.Depois)))
            throw new ValidacaoException(EndossoInvalido, "alteracoes", "Indique pelo menos uma alteração, com o campo e o valor novo.");
        var endosso = new Endosso
        {
            ApoliceId = apolice.Id, Numero = (await riscos.ListEndossosAsync(id, ct)).Count + 1, Motivo = motivo,
            AlteracoesJson = System.Text.Json.JsonSerializer.Serialize(request.Alteracoes.Select(a => new AlteracaoEndossoResponse(a.Campo.Trim(), a.Antes?.Trim(), a.Depois.Trim()))),
            RegistadoPor = actor.Nome, RegistadoEm = clock.AgoraUtc
        };
        await riscos.AddEndossoAsync(endosso, ct);
        await auditoria.RegistarAsync(AccoesAuditoria.RegistarEndosso, EntidadesAuditoria.Apolice, apolice.Id,
            $"Endosso {endosso.Numero} à apólice {apolice.Numero}. Motivo: {motivo}. " +
            string.Join("; ", request.Alteracoes.Select(a => $"{a.Campo}: {a.Antes ?? "—"} → {a.Depois}")), ct);
        await unitOfWork.SaveChangesAsync(ct);
        return ToResponse(endosso);
    }

    private static EndossoResponse ToResponse(Endosso e) => new(e.Id, e.ApoliceId, e.Numero, e.Motivo,
        System.Text.Json.JsonSerializer.Deserialize<List<AlteracaoEndossoResponse>>(e.AlteracoesJson) ?? [], e.RegistadoPor, e.RegistadoEm);

    /// <summary>Atalho por apólice para POST /indemnizacoes/{id}/confirmar-pagamento-simulado (mesmas regras: só de Autorizada).</summary>
    public async Task<IndemnizacaoResponse> PagarIndemnizacaoSimuladaAsync(Guid id, CancellationToken ct)
    {
        var apolice = await repository.GetByIdAsync(id, ct)
            ?? throw new NotFoundException("Apólice não encontrada.");
        var indemnizacao = await indemnizacaoRepository.GetByApoliceAsync(apolice.Id, ct)
            ?? throw new DomainException("Esta apólice ainda não tem decisão de indemnização.");
        await indemnizacaoService.ConfirmarPagamentoSimuladoAsync(indemnizacao.Id, ct);
        return IndemnizacaoService.ToResponse((await indemnizacaoRepository.GetByApoliceAsync(apolice.Id, ct))!);
    }

    public async Task<ApoliceResponse> GetByIdAsync(Guid id, CancellationToken ct)
    {
        await acesso.ExigirAsync(RecursoProtegido.Apolice, id, ct);
        var apolice = await repository.GetByIdAsync(id, ct)
            ?? throw new NotFoundException("Apólice não encontrada.");
        return ComAccoes(ApoliceMapper.ToResponse(apolice, clock));
    }

    public async Task<IReadOnlyList<ApoliceResponse>> ListAsync(Guid? agricultorId, CancellationToken ct) =>
        (await repository.ListAsync(agricultorId, ct)).Select(a => ComAccoes(ApoliceMapper.ToResponse(a, clock))).ToList();

    private ApoliceResponse ComAccoes(ApoliceResponse r) => r with { ProximasAccoes = accoes?.DaApolice(r.Id, r.Estado) ?? [] };
}
