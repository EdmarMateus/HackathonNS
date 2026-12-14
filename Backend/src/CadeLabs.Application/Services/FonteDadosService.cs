using CadeLabs.Application.Auditoria;
using CadeLabs.Application.Calculators;
using CadeLabs.Application.Configuracao;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Seguranca;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;
using CadeLabs.Domain.Regras;

namespace CadeLabs.Application.Services;

public class FonteDadosService(
    IFonteDadosRepository fontes,
    IAtribuicaoFonteRepository atribuicoes,
    ILocalObservacaoRepository locais,
    IObservacaoPrecipitacaoRepository observacoes,
    IVersaoConjuntoDadosRepository versoes,
    IAuditoriaService auditoria,
    IActorContext actor,
    OpcoesObservacoes opcoes,
    IUnitOfWork unitOfWork) : IFonteDadosService
{
    public const int MaxMotivo = 500;

    public async Task<IReadOnlyList<FonteResponse>> ListAsync(CancellationToken ct) =>
        (await fontes.ListAsync(ct)).Select(ToResponse).ToList();

    public async Task<FonteResponse> AlterarEstadoAsync(Guid id, AlterarEstadoFonteRequest request, CancellationToken ct)
    {
        Permissoes.ExigirFuncionario(actor, "alterar o estado de uma fonte de dados");
        if (request.Activa is null && request.Estado is null && request.Papel is null)
            throw new ValidacaoException("SEM_ALTERACOES", "activa", "Indique pelo menos um de: activa, estado, papel.");
        var motivo = Motivo(request.Motivo);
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
            .Select(a => ToResponse(a, porFonte[a.FonteDadosId], efectivas.Contains(a.Id)))
            .ToList();
    }

    public async Task<AtribuicaoFonteResponse> AlterarPapelAtribuicaoAsync(Guid id, AlterarPapelAtribuicaoRequest request, CancellationToken ct)
    {
        Permissoes.ExigirFuncionario(actor, "mudar o papel de uma fonte");
        if (request.Papel is null)
            throw new ValidacaoException("CAMPO_OBRIGATORIO", "papel", "Indique o novo papel.");
        if (!Enum.IsDefined(request.Papel.Value))
            throw new ValidacaoException("PAPEL_INVALIDO", "papel", "Papel desconhecido.");
        var motivo = Motivo(request.Motivo);

        var atribuicao = await atribuicoes.GetByIdAsync(id, ct) ?? throw new NotFoundException("Atribuição de fonte não encontrada.");
        var novo = request.Papel.Value;
        var fonte = await fontes.GetByIdAsync(atribuicao.FonteDadosId, ct) ?? throw new NotFoundException("Fonte de dados não encontrada.");
        if (atribuicao.Papel == novo)
            return await RespostaAsync(atribuicao, fonte, ct);
        if (await atribuicoes.ExistsAsync(atribuicao.Provincia, atribuicao.FonteDadosId, novo, ct))
            throw new ValidacaoException("ATRIBUICAO_DUPLICADA", "papel",
                $"{fonte.Codigo} já tem o papel {novo.GetDescription().ToLowerInvariant()} em {atribuicao.Provincia.GetDescription()}.");

        var antes = $"{fonte.Codigo} em {atribuicao.Provincia.GetDescription()} ({atribuicao.RegiaoClimatica.GetDescription()}): " +
                    $"{atribuicao.Papel.GetDescription()}, prioridade {atribuicao.Prioridade}";
        atribuicao.Papel = novo;
        await auditoria.RegistarAsync(AccoesAuditoria.AlterarPapelAtribuicao, EntidadesAuditoria.AtribuicaoFonte, atribuicao.Id,
            $"Antes: {antes}. Depois: {novo.GetDescription()}, prioridade {atribuicao.Prioridade}. Motivo: {motivo}", ct);
        await unitOfWork.SaveChangesAsync(ct);
        return await RespostaAsync(atribuicao, fonte, ct);
    }

    public async Task<ComparacaoFontesResponse> CompararAsync(Guid fonteId, Guid contraFonteId, RegiaoClimatica regiao, DateOnly inicio, DateOnly fim, CancellationToken ct)
    {
        if (!Enum.IsDefined(regiao))
            throw new ValidacaoException("REGIAO_INVALIDA", "regiao", "Região desconhecida.");
        if (fim < inicio)
            throw new ValidacaoException("PERIODO_INVALIDO", "fim", "O fim tem de ser igual ou posterior ao início.");
        if (PeriodoObservacao.Dias(inicio, fim) > opcoes.MaxDiasComparacao)
            throw new ValidacaoException("PERIODO_LONGO_DEMAIS", "fim", $"No máximo {opcoes.MaxDiasComparacao} dias por comparação.");
        if (fonteId == contraFonteId)
            throw new ValidacaoException("MESMA_FONTE", "contra", "Escolha outra fonte para comparar.");
        var a = await fontes.GetByIdAsync(fonteId, ct) ?? throw new NotFoundException("Fonte de dados não encontrada.");
        var b = await fontes.GetByIdAsync(contraFonteId, ct) ?? throw new NotFoundException("Fonte de comparação não encontrada.");

        var locaisRegiao = (await locais.ListByRegiaoAsync(regiao, ct)).OrderBy(l => l.Codigo).ToList();
        var pentadas = AgregacaoPentadas.Pentadas(inicio, fim);
        var lista = locaisRegiao.Count == 0 ? []
            : await observacoes.ListAsync([a.Id, b.Id], locaisRegiao.Select(l => l.Id).ToList(), inicio, fim, ct);
        var estados = (await versoes.ListByIdsAsync(lista.Select(o => o.VersaoId).Distinct().ToList(), ct)).ToDictionary(v => v.Id, v => v.Estado);

        IReadOnlyDictionary<string, IReadOnlyDictionary<DateOnly, ValorPentada>> Valores(Guid fonte) =>
            locaisRegiao.ToDictionary(l => l.Codigo, l => AgregacaoPentadas.Agregar(
                lista.Where(o => o.FonteDadosId == fonte && o.LocalObservacaoId == l.Id), estados, pentadas, usarCalibrados: false));

        var (linhas, resumo) = ComparacaoFontesCalculator.Comparar(locaisRegiao.Select(l => l.Codigo).ToList(), pentadas, Valores(a.Id), Valores(b.Id));
        var explicacao = resumo.PentadasComparadas == 0
            ? $"Sem pêntadas com valores de {a.Codigo} e {b.Codigo} em {regiao.GetDescription()} entre {inicio.ToData()} e {fim.ToData()}."
            : $"{a.Codigo} comparada com {b.Codigo} em {regiao.GetDescription()}: {resumo.PentadasComparadas} pêntadas com as duas fontes, " +
              $"{resumo.PentadasEmFalta} com pelo menos uma em falta. Viés médio ({a.Codigo} − {b.Codigo}): {resumo.ViesMedio!.Value.ToMm()}. " +
              (resumo.Correlacao is { } r ? $"Correlação: {r:0.0000}." : $"Correlação: não calculada (menos de {ComparacaoFontesCalculator.MinimoParesCorrelacao} pares ou valores constantes).");

        return new ComparacaoFontesResponse(a.Codigo, b.Codigo, regiao, inicio, fim, locaisRegiao.Select(l => l.Codigo).ToList(),
            linhas.Select(l => new LinhaComparacaoResponse(l.LocalCodigo, l.Inicio, l.Fim, l.MilimetrosA, l.MilimetrosB, l.Diferenca)).ToList(),
            new ResumoComparacaoResponse(resumo.Pentadas, resumo.PentadasComparadas, resumo.PentadasEmFalta, resumo.ViesMedio, resumo.Correlacao),
            ComparacaoFontesCalculator.Metodo, explicacao);
    }

    private async Task<AtribuicaoFonteResponse> RespostaAsync(AtribuicaoFonte atribuicao, FonteDados fonte, CancellationToken ct)
    {
        var porFonte = (await fontes.ListAsync(ct)).ToDictionary(f => f.Id);
        var todas = (await atribuicoes.ListAsync(ct)).Select(x => x.Id == atribuicao.Id ? atribuicao : x).ToList();
        return ToResponse(atribuicao, fonte, ResolucaoFontes.Efectivas(todas, porFonte).Contains(atribuicao.Id));
    }

    private static string Motivo(string? texto)
    {
        var motivo = texto?.Trim();
        if (string.IsNullOrWhiteSpace(motivo))
            throw new ValidacaoException("MOTIVO_OBRIGATORIO", "motivo", "Indique o motivo da alteração (fica na auditoria).");
        if (motivo.Length > MaxMotivo)
            throw new ValidacaoException("MOTIVO_LONGO_DEMAIS", "motivo", $"O motivo tem no máximo {MaxMotivo} caracteres.");
        return motivo;
    }

    private static AtribuicaoFonteResponse ToResponse(AtribuicaoFonte a, FonteDados f, bool efectiva)
    {
        var papel = a.Papel.GetDescription().ToLowerInvariant();
        var nota = a.Papel switch
        {
            PapelFonte.Sombra => $"{f.Nome} está em sombra: é ingerida e comparada, mas não entra nas decisões.",
            PapelFonte.Desactivada => $"{f.Nome} está desactivada nesta província.",
            _ when efectiva => $"{f.Nome} serve de {papel} nesta província.",
            _ when !f.Activa => $"{f.Nome} está inactiva.",
            _ when !ResolucaoFontes.Elegivel(f, a.Papel) => $"{f.Nome} está em {f.Estado.GetDescription().ToLowerInvariant()}: ainda não pode servir de {papel}.",
            _ => "Em reserva: há outra fonte com prioridade mais alta."
        };
        if (!a.RegiaoValidada) nota += " Região da província a validar com o INAMET.";
        return new AtribuicaoFonteResponse(a.Id, a.RegiaoClimatica, a.RegiaoClimatica.GetDescription(), a.Provincia,
            a.Provincia.GetDescription(), f.Id, f.Codigo, f.Nome, a.Papel, a.Prioridade, efectiva, a.RegiaoValidada, nota);
    }

    private static string Resumo(FonteDados f) =>
        $"{f.Papel.GetDescription()} · {f.Estado.GetDescription()} · {(f.Activa ? "activa" : "inactiva")}";

    private static FonteResponse ToResponse(FonteDados f) =>
        new(f.Id, f.Codigo, f.Nome, f.Tipo, f.Papel, f.Estado, f.Activa, f.ResolucaoTemporal, f.Licenca, f.CustoNota, f.Justificacao,
            f.TipoAdapter, f.ConfigJson, $"{f.Nome} · {Resumo(f)}");
}
