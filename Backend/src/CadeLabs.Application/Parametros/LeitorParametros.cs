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
}
