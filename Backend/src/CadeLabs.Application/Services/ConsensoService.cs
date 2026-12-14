using CadeLabs.Application.Calculators;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Interfaces;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;
using CadeLabs.Domain.Regras;

namespace CadeLabs.Application.Services;

/// <summary>
/// Lê atribuições, fontes e observações e entrega-as ao <see cref="ConsensoCalculator"/> (função pura).
/// Não conhece nomes de fontes: quem decide sai dos papéis gravados em AtribuicaoFonte.
/// </summary>
public class ConsensoService(
    IAtribuicaoFonteRepository atribuicoes,
    IFonteDadosRepository fontes,
    ILocalObservacaoRepository locais,
    IObservacaoPrecipitacaoRepository observacoes,
    IVersaoConjuntoDadosRepository versoes) : IConsensoService
{
    public const int MaxDias = 366;

    public async Task<ConsensoResponse> CalcularAsync(Provincia provincia, Guid localId, DateOnly inicio, DateOnly fim, CancellationToken ct)
    {
        if (!Enum.IsDefined(provincia))
            throw new ValidacaoException("PROVINCIA_INVALIDA", "provincia", "Província desconhecida.");
        if (fim < inicio)
            throw new ValidacaoException("PERIODO_INVALIDO", "fim", "O fim tem de ser igual ou posterior ao início.");
        if (PeriodoObservacao.Dias(inicio, fim) > MaxDias)
            throw new ValidacaoException("PERIODO_LONGO_DEMAIS", "fim", $"No máximo {MaxDias} dias por consulta.");
        var local = await locais.GetByIdAsync(localId, ct) ?? throw new NotFoundException("Local de observação não encontrado.");

        var daProvincia = (await atribuicoes.ListAsync(ct)).Where(a => a.Provincia == provincia).ToList();
        var porFonte = (await fontes.ListAsync(ct)).ToDictionary(f => f.Id);
        var fonteIds = daProvincia.Select(a => a.FonteDadosId).Distinct().ToList();
        var lista = fonteIds.Count == 0 ? [] : await observacoes.ListAsync(fonteIds, [local.Id], inicio, fim, ct);
        var estados = (await versoes.ListByIdsAsync(lista.Select(o => o.VersaoId).Distinct().ToList(), ct)).ToDictionary(v => v.Id, v => v.Estado);
        var pentadas = AgregacaoPentadas.Pentadas(inicio, fim);

        var valores = fonteIds.ToDictionary(id => id, id => AgregacaoPentadas.Agregar(
            lista.Where(o => o.FonteDadosId == id), estados, pentadas, usarCalibrados: true));
        var resultado = ConsensoCalculator.Calcular(daProvincia, porFonte, pentadas, valores);

        static ValorFonteConsensoResponse Dto(ValorFonteConsenso v) => new(v.FonteCodigo, v.Papel, v.Milimetros, v.Calibrado, v.Diferenca);
        return new ConsensoResponse(provincia, local.Codigo, inicio, fim, resultado.Select(r => new PentadaConsensoResponse(
            r.Inicio, r.Fim, r.Milimetros, r.Decisora is null ? null : Dto(r.Decisora), r.Outras.Select(Dto).ToList(), r.Explicacao)).ToList());
    }
}
