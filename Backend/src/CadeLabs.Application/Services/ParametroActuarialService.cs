using System.Globalization;
using CadeLabs.Application.Auditoria;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Seguranca;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;

namespace CadeLabs.Application.Services;

public class ParametroActuarialService(
    IParametroActuarialRepository parametros,
    IAuditoriaService auditoria,
    IActorContext actor,
    IUnitOfWork unitOfWork) : IParametroActuarialService
{
    public async Task<IReadOnlyList<ParametroActuarialResponse>> ListAsync(CancellationToken ct) =>
        (await parametros.ListAsync(ct)).Select(ToResponse).ToList();

    public async Task<ParametroActuarialResponse> GetAsync(string codigo, CancellationToken ct) =>
        ToResponse(await parametros.GetByCodigoAsync(codigo, ct) ?? throw new NotFoundException($"Parâmetro {codigo} não encontrado."));

    public async Task<ParametroActuarialResponse> AlterarAsync(string codigo, AlterarParametroRequest r, CancellationToken ct)
    {
        Permissoes.ExigirFuncionario(actor, "alterar um parâmetro actuarial");
        var motivo = r.Motivo?.Trim();
        if (string.IsNullOrWhiteSpace(motivo))
            throw new ValidacaoException("MOTIVO_OBRIGATORIO", "motivo", "Indique o motivo da alteração (fica na auditoria).");
        if (r.Estado is { } e && !Enum.IsDefined(e))
            throw new ValidacaoException("ESTADO_INVALIDO", "estado", "Estado desconhecido (Ilustrativo, Provisorio, Calibrado, Oficial).");
        var p = await parametros.GetByCodigoAsync(codigo, ct) ?? throw new NotFoundException($"Parâmetro {codigo} não encontrado.");
        var validoDe = r.ValidoDe ?? p.ValidoDe;
        var validoAte = r.ValidoAte ?? p.ValidoAte;
        if (validoAte is { } ate && ate < validoDe)
            throw new ValidacaoException("PERIODO_INVALIDO", "validoAte", "validoAte tem de ser igual ou posterior a validoDe.");

        var antes = Resumo(p);
        p.Valor = r.Valor ?? p.Valor;
        p.Estado = r.Estado ?? p.Estado;
        p.Justificacao = r.Justificacao?.Trim() ?? p.Justificacao;
        p.Origem = r.Origem?.Trim() ?? p.Origem;
        p.AprovadoPor = r.AprovadoPor?.Trim() ?? p.AprovadoPor;
        p.ReferenciaDocumento = r.ReferenciaDocumento?.Trim() ?? p.ReferenciaDocumento;
        p.ValidoDe = validoDe;
        p.ValidoAte = validoAte;
        if (Resumo(p) == antes) return ToResponse(p);
        p.Versao++;
        await auditoria.RegistarAsync(AccoesAuditoria.AlterarParametroActuarial, EntidadesAuditoria.ParametroActuarial, p.Id,
            $"{p.Codigo}. Antes: {antes}. Depois: {Resumo(p)} (versão {p.Versao}). Motivo: {motivo}", ct);
        await unitOfWork.SaveChangesAsync(ct);
        return ToResponse(p);
    }

    private static string Resumo(ParametroActuarial p) =>
        $"{p.Valor.ToString(CultureInfo.InvariantCulture)} {p.Unidade}, {p.Estado.GetDescription().ToLowerInvariant()}, " +
        $"válido de {p.ValidoDe:yyyy-MM-dd}{(p.ValidoAte is { } a ? $" a {a:yyyy-MM-dd}" : "")}, origem \"{p.Origem}\"" +
        (p.AprovadoPor is { } ap ? $", aprovado por {ap}" : "") + (p.ReferenciaDocumento is { } d ? $", ref. {d}" : "") +
        $", justificação \"{p.Justificacao}\"";

    public static ParametroActuarialResponse ToResponse(ParametroActuarial p) =>
        new(p.Id, p.Codigo, p.Descricao, p.Valor, p.Unidade, p.Escopo, p.EscopoId, p.Estado, p.Origem, p.Justificacao, p.Versao,
            p.ValidoDe, p.ValidoAte, p.AprovadoPor, p.ReferenciaDocumento, p.Incerteza, p.Metodo, p.PeriodoInicio, p.PeriodoFim);
}
