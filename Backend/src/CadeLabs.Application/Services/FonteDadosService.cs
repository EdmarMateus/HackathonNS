using CadeLabs.Application.Auditoria;
using CadeLabs.Application.Calculators;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Seguranca;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;

namespace CadeLabs.Application.Services;

public class FonteDadosService(
    IFonteDadosRepository fontes,
    IAtribuicaoFonteRepository atribuicoes,
    IAuditoriaService auditoria,
    IActorContext actor,
    IUnitOfWork unitOfWork) : IFonteDadosService
{
    public async Task<IReadOnlyList<FonteResponse>> ListAsync(CancellationToken ct) =>
        (await fontes.ListAsync(ct)).Select(ToResponse).ToList();

    public async Task<FonteResponse> AlterarEstadoAsync(Guid id, AlterarEstadoFonteRequest request, CancellationToken ct)
    {
        Permissoes.ExigirFuncionario(actor, "alterar o estado de uma fonte de dados");
        if (request.Activa is null && request.Estado is null && request.Papel is null)
            throw new ValidacaoException("SEM_ALTERACOES", "activa", "Indique pelo menos um de: activa, estado, papel.");
        var motivo = request.Motivo?.Trim();
        if (string.IsNullOrWhiteSpace(motivo))
            throw new ValidacaoException("MOTIVO_OBRIGATORIO", "motivo", "Indique o motivo da alteração (fica na auditoria).");
        if (motivo.Length > 500)
            throw new ValidacaoException("MOTIVO_LONGO_DEMAIS", "motivo", "O motivo tem no máximo 500 caracteres.");
        if (request.Estado is { } e && !Enum.IsDefined(e))
            throw new ValidacaoException("ESTADO_INVALIDO", "estado", "Estado desconhecido.");
        if (request.Papel is { } p && !Enum.IsDefined(p))
            throw new ValidacaoException("PAPEL_INVALIDO", "papel", "Papel desconhecido.");

        var fonte = await fontes.GetByIdAsync(id, ct) ?? throw new NotFoundException("Fonte de dados não encontrada.");
        var antes = Resumo(fonte);
        fonte.Activa = request.Activa ?? fonte.Activa;
        fonte.Estado = request.Estado ?? fonte.Estado;
        fonte.Papel = request.Papel ?? fonte.Papel;
        var depois = Resumo(fonte);
        if (antes == depois)
            return ToResponse(fonte);

        await auditoria.RegistarAsync(AccoesAuditoria.AlterarEstadoFonte, EntidadesAuditoria.FonteDados, fonte.Id,
            $"Antes: {antes}. Depois: {depois}. Motivo: {motivo}", ct);
        await unitOfWork.SaveChangesAsync(ct);
        return ToResponse(fonte);
    }

    public async Task<IReadOnlyList<AtribuicaoFonteResponse>> ListAtribuicoesAsync(RegiaoClimatica? regiao, Provincia? provincia, CancellationToken ct)
    {
        var porFonte = (await fontes.ListAsync(ct)).ToDictionary(f => f.Id);
        var todas = await atribuicoes.ListAsync(ct);
        var efectivas = ResolucaoFontes.Efectivas(todas, porFonte);

        return todas
            .Where(a => regiao is null || a.RegiaoClimatica == regiao)
            .Where(a => provincia is null || a.Provincia == provincia)
            .OrderBy(a => a.RegiaoClimatica).ThenBy(a => a.Provincia).ThenBy(a => a.Papel).ThenBy(a => a.Prioridade)
            .Select(a =>
            {
                var f = porFonte[a.FonteDadosId];
                var efectiva = efectivas.Contains(a.Id);
                var nota = efectiva ? $"{f.Nome} serve de {a.Papel.GetDescription().ToLowerInvariant()} nesta província."
                    : !f.Activa ? $"{f.Nome} está inactiva."
                    : !ResolucaoFontes.Elegivel(f, a.Papel) ? $"{f.Nome} está em {f.Estado.GetDescription().ToLowerInvariant()}: ainda não pode servir de {a.Papel.GetDescription().ToLowerInvariant()}."
                    : "Em reserva: há outra fonte com prioridade mais alta.";
                if (!a.RegiaoValidada) nota += " Região da província a validar com o INAMET.";
                return new AtribuicaoFonteResponse(a.Id, a.RegiaoClimatica, a.RegiaoClimatica.GetDescription(), a.Provincia,
                    a.Provincia.GetDescription(), f.Id, f.Codigo, f.Nome, a.Papel, a.Prioridade, efectiva, a.RegiaoValidada, nota);
            })
            .ToList();
    }

    private static string Resumo(FonteDados f) =>
        $"{f.Papel.GetDescription()} · {f.Estado.GetDescription()} · {(f.Activa ? "activa" : "inactiva")}";

    private static FonteResponse ToResponse(FonteDados f) =>
        new(f.Id, f.Codigo, f.Nome, f.Tipo, f.Papel, f.Estado, f.Activa, f.ResolucaoTemporal, f.Licenca, f.CustoNota, f.Justificacao,
            $"{f.Nome} · {Resumo(f)}");
}
