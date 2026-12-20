using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;

namespace CadeLabs.Application.Parametros;

/// <summary>Lê parâmetros actuariais em vigor. Um que falte ou esteja fora da validade dá PARAMETRO_EM_FALTA (nunca um valor por omissão).</summary>
public static class LeitorParametros
{
    public const string CodigoEmFalta = "PARAMETRO_EM_FALTA";

    public static async Task<IReadOnlyDictionary<string, ParametroActuarial>> ObterAsync(IParametroActuarialRepository repo,
        IEnumerable<string> codigos, DateOnly hoje, CancellationToken ct)
    {
        var lidos = new Dictionary<string, ParametroActuarial>(StringComparer.OrdinalIgnoreCase);
        var erros = new Dictionary<string, string[]>();
        foreach (var codigo in codigos)
        {
            var p = await repo.GetByCodigoAsync(codigo, ct);
            if (p is null)
                erros[codigo] = [$"{CodigoEmFalta}: o parâmetro {codigo} não existe em parametros_actuariais."];
            else if (p.ValidoDe > hoje || p.ValidoAte is { } ate && ate < hoje)
                erros[codigo] = [$"{CodigoEmFalta}: o parâmetro {codigo} não está em vigor hoje (válido de {p.ValidoDe:yyyy-MM-dd}{(p.ValidoAte is { } a ? $" a {a:yyyy-MM-dd}" : "")})."];
            else lidos[codigo] = p;
        }
        if (erros.Count > 0)
            throw new ValidacaoException(CodigoEmFalta, "Faltam parâmetros actuariais: o cálculo não continua sem eles.", erros);
        return lidos;
    }

    /// <summary>
    /// Os parâmetros na versão que valia em <paramref name="quando"/> (emissão da apólice): uma alteração posterior não muda as
    /// regras de um seguro a decorrer. Um parâmetro que nunca mudou dá o valor em vigor.
    /// </summary>
    public static async Task<IReadOnlyDictionary<string, ParametroActuarial>> NaDataAsync(IParametroActuarialRepository repo,
        IEnumerable<string> codigos, DateTime quando, DateOnly hoje, CancellationToken ct)
    {
        var r = new Dictionary<string, ParametroActuarial>(StringComparer.OrdinalIgnoreCase);
        foreach (var (codigo, p) in await ObterAsync(repo, codigos, hoje, ct))
        {
            var versoes = await repo.ListVersoesAsync(codigo, ct);
            // A versão inicial só se fotografa na primeira alteração: antes de todas as fotografias valia a mais antiga.
            var v = versoes.Where(x => x.CreatedAt <= quando).MaxBy(x => x.Versao) ?? versoes.MinBy(x => x.Versao);
            r[codigo] = v is null || v.Versao == p.Versao ? p : new ParametroActuarial
            {
                Id = p.Id, Codigo = p.Codigo, Descricao = p.Descricao, Escopo = p.Escopo, EscopoId = p.EscopoId, Versao = v.Versao, Valor = v.Valor,
                Unidade = v.Unidade, Estado = v.Estado, OrigemTipo = v.OrigemTipo, Origem = v.Origem, Justificacao = v.Justificacao,
                ValidoDe = v.ValidoDe, ValidoAte = v.ValidoAte, AprovadoPor = v.AprovadoPor, ReferenciaDocumento = v.ReferenciaDocumento
            };
        }
        return r;
    }
}
