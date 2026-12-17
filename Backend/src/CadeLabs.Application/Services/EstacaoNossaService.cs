using CadeLabs.Application.Auditoria;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Interfaces;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;

namespace CadeLabs.Application.Services;

public interface IEstacaoNossaService
{
    Task<IReadOnlyList<EstacaoNossaResponse>> ListAsync(Provincia? provincia, EstadoLocalObservacao? estado, CancellationToken ct);
    Task<IReadOnlyList<ValorSerieNossaResponse>> SerieAsync(Guid id, DateOnly? de, DateOnly? ate, CancellationToken ct);
    Task<QualidadeEstacaoResponse> QualidadeAsync(Guid id, DateOnly? de, DateOnly? ate, CancellationToken ct);
    Task<EstacaoNossaResponse> MudarEstadoAsync(Guid id, MudarEstadoEstacaoRequest request, CancellationToken ct);
}

/// <summary>Estações dos pacotes da NOSSA (LocalObservacao do tipo Estação): lista, série, qualidade e estado (P1f).</summary>
public class EstacaoNossaService(
    ILocalObservacaoRepository locais,
    IConsultasVolume consultas,
    IAuditoriaService auditoria,
    IClock clock,
    IUnitOfWork unitOfWork,
    IQualidadeDadosService? qualidade = null,
    IFonteDadosRepository? fontes = null) : IEstacaoNossaService
{
    public const string MudancaInvalida = "ESTADO_ESTACAO_INVALIDO";
    /// <summary>Janela por omissão da série e da qualidade (dias). Não é regra de negócio: só o tamanho da consulta.</summary>
    public const int DiasPorOmissao = 365;

    public async Task<IReadOnlyList<EstacaoNossaResponse>> ListAsync(Provincia? provincia, EstadoLocalObservacao? estado, CancellationToken ct) =>
        (await locais.ListAsync(ct))
            .Where(l => l.Tipo == TipoLocalObservacao.Estacao && (provincia is null || l.Provincia == provincia) && (estado is null || l.Estado == estado))
            .OrderBy(l => l.Codigo).Select(ToResponse).ToList();

    public async Task<IReadOnlyList<ValorSerieNossaResponse>> SerieAsync(Guid id, DateOnly? de, DateOnly? ate, CancellationToken ct)
    {
        var (_, d, a) = await JanelaAsync(id, de, ate, ct);
        return (await consultas.JanelaAsync(id, null, d, a, ct)).OrderBy(o => o.Inicio)
            .Select(o => new ValorSerieNossaResponse(o.FonteDadosId, o.Inicio, o.Fim, o.Granularidade, o.Milimetros, o.Qualidade)).ToList();
    }

    public async Task<QualidadeEstacaoResponse> QualidadeAsync(Guid id, DateOnly? de, DateOnly? ate, CancellationToken ct)
    {
        var (_, d, a) = await JanelaAsync(id, de, ate, ct);
        var obs = await consultas.JanelaAsync(id, null, d, a, ct);
        var local = await ObterAsync(id, ct);
        var saude = new List<SaudeLocalResponse>();
        if (qualidade is not null && fontes is not null)
            foreach (var fonteId in obs.Select(o => o.FonteDadosId).Distinct())
                if (await qualidade.SaudeLocalAsync(fonteId, id, ct) is { } s) saude.Add(s);
        return Qualidade(id, d, a, obs) with
        {
            PorEstadoQualidade = Enum.GetValues<EstadoQualidadeObservacao>().ToDictionary(e => e, e => obs.Count(o => o.EstadoQualidade == e)),
            Virtual = local.Virtual,
            Saude = saude
        };
    }

    /// <summary>Pura: contagens e completude. Suspeito e EmFalta não contam como dias com valor.</summary>
    public static QualidadeEstacaoResponse Qualidade(Guid id, DateOnly de, DateOnly ate, IReadOnlyList<ObservacaoLeve> obs)
    {
        var dias = ate.DayNumber - de.DayNumber + 1;
        var comValor = obs.Where(o => o.Milimetros is not null && o.Qualidade is not (QualidadeObservacao.Suspeito or QualidadeObservacao.EmFalta))
            .SelectMany(o => Enumerable.Range(0, o.Fim.DayNumber - o.Inicio.DayNumber + 1).Select(i => o.Inicio.AddDays(i)))
            .Where(x => x >= de && x <= ate).Distinct().Count();
        var por = Enum.GetValues<QualidadeObservacao>().ToDictionary(q => q, q => obs.Count(o => o.Qualidade == q));
        return new QualidadeEstacaoResponse(id, de, ate, dias, comValor, dias == 0 ? 0 : Math.Round(comValor * 100m / dias, 1, MidpointRounding.AwayFromZero),
            por, por[QualidadeObservacao.Suspeito], obs.Count == 0 ? null : obs.Min(o => o.Inicio), obs.Count == 0 ? null : obs.Max(o => o.Fim),
            "Observações Suspeito não entram nas pêntadas nem na normal (ficam em falta, nunca zero).");
    }

    public async Task<EstacaoNossaResponse> MudarEstadoAsync(Guid id, MudarEstadoEstacaoRequest r, CancellationToken ct)
    {
        var local = await ObterAsync(id, ct);
        var motivo = r.Motivo?.Trim() ?? "";
        if (motivo.Length < 5)
            throw new ValidacaoException(MudancaInvalida, "motivo", "Explique a mudança de estado (pelo menos 5 caracteres).");
        if (local.Estado == EstadoLocalObservacao.Fundida)
            throw new ConflitoException(MudancaInvalida, "A estação já foi fundida noutra: mude a estação que ficou.");
        Guid? destino = null;
        if (r.Estado == EstadoLocalObservacao.Fundida)
        {
            var alvo = r.FundirComId is { } f ? await locais.GetByIdAsync(f, ct) : null;
            if (alvo is null || alvo.Id == local.Id || alvo.Tipo != TipoLocalObservacao.Estacao || alvo.Estado == EstadoLocalObservacao.Fundida)
                throw new ValidacaoException(MudancaInvalida, "fundirComId", "Indique outra estação, não fundida, em que esta se funde.");
            destino = alvo.Id;
        }
        else if (r.FundirComId is not null)
            throw new ValidacaoException(MudancaInvalida, "fundirComId", "fundirComId só se usa com o estado Fundida.");

        var antes = local.Estado;
        local.Estado = r.Estado;
        local.FundidaEmId = destino;
        local.MotivoEstado = motivo;
        await auditoria.RegistarAsync("MudarEstadoEstacao", EntidadesAuditoria.LocalObservacao, local.Id,
            $"Estado: {antes} → {r.Estado}{(destino is null ? "" : $" (fundida em {destino})")}. Motivo: {motivo}", ct);
        await unitOfWork.SaveChangesAsync(ct);
        return ToResponse(local);
    }

    private async Task<(LocalObservacao Local, DateOnly De, DateOnly Ate)> JanelaAsync(Guid id, DateOnly? de, DateOnly? ate, CancellationToken ct)
    {
        var local = await ObterAsync(id, ct);
        var a = ate ?? clock.Hoje;
        var d = de ?? a.AddDays(-(DiasPorOmissao - 1));
        if (d > a) throw new ValidacaoException(MudancaInvalida, "de", "A data inicial é depois da final.");
        return (local, d, a);
    }

    private async Task<LocalObservacao> ObterAsync(Guid id, CancellationToken ct)
    {
        var l = await locais.GetByIdAsync(id, ct);
        return l is { Tipo: TipoLocalObservacao.Estacao } ? l : throw new NotFoundException("Estação não encontrada.");
    }

    private static EstacaoNossaResponse ToResponse(LocalObservacao l) =>
        new(l.Id, l.Codigo, l.Latitude, l.Longitude, l.Altitude, l.Provincia, l.Regiao, l.Estado, l.Estado.GetDescription(), l.FundidaEmId, l.MotivoEstado);
}
