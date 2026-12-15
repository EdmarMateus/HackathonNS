using System.Globalization;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;

namespace CadeLabs.Application.Parametros;

/// <summary>
/// Regras puras dos parâmetros actuariais (P3a). Oficial só com referência ao documento da NOSSA; Calibrado só com método e
/// período do backtest; valor dentro de ValorMin–ValorMax; publicar com parâmetros não Oficial nem Calibrado exige motivo por parâmetro.
/// </summary>
public static class RegrasParametro
{
    public const string AvisoIlustrativo = "PARAMETRO_ILUSTRATIVO";
    public const string OficialSemReferencia = "PARAMETRO_OFICIAL_SEM_REFERENCIA";
    public const string CalibradoSemMetodo = "PARAMETRO_CALIBRADO_SEM_METODO";
    public const string ForaDoIntervalo = "PARAMETRO_FORA_DO_INTERVALO";
    public const string IncertezaInvalida = "PARAMETRO_INCERTEZA_INVALIDA";
    public const string IlustrativoSemMotivo = "PARAMETRO_ILUSTRATIVO_SEM_MOTIVO";

    /// <summary>Oficial e Calibrado podem ser usados sem motivo; Ilustrativo e Provisório não.</summary>
    public static bool Confirmado(EstadoParametro e) => e is EstadoParametro.Oficial or EstadoParametro.Calibrado;

    /// <summary>Erros (código: mensagem) do parâmetro no estado em que ficaria. Lista vazia: válido.</summary>
    public static IReadOnlyList<string> Validar(ParametroActuarial p)
    {
        var erros = new List<string>();
        if (p.Estado == EstadoParametro.Oficial && string.IsNullOrWhiteSpace(p.ReferenciaDocumento))
            erros.Add($"{OficialSemReferencia}: {p.Codigo} só passa a Oficial com a referência do documento da NOSSA.");
        if (p.Estado == EstadoParametro.Calibrado && (string.IsNullOrWhiteSpace(p.Metodo) || p.PeriodoInicio is null || p.PeriodoFim is null))
            erros.Add($"{CalibradoSemMetodo}: {p.Codigo} só passa a Calibrado com o método e o período dos dados do backtest.");
        if (p.PeriodoInicio is { } pi && p.PeriodoFim is { } pf && pf < pi)
            erros.Add($"{CalibradoSemMetodo}: o fim do período dos dados de {p.Codigo} é anterior ao início.");
        if (p.ValorMin is { } min && p.Valor < min || p.ValorMax is { } max && p.Valor > max)
            erros.Add($"{ForaDoIntervalo}: {p.Codigo} = {Num(p.Valor)} {p.Unidade} fora do intervalo aceite ({Intervalo(p)}).");
        if (p.IncertezaMin is { } a && p.IncertezaMax is { } b && (a > b || p.Valor < a || p.Valor > b))
            erros.Add($"{IncertezaInvalida}: a incerteza de {p.Codigo} tem de ir do mínimo ao máximo e conter o valor ({Num(p.Valor)}).");
        return erros;
    }

    /// <summary>
    /// Verifica a publicação de um produto: cada parâmetro que não seja Oficial nem Calibrado precisa de motivo.
    /// Devolve os avisos PARAMETRO_ILUSTRATIVO a mostrar (simulação, apólice, painel); lança se faltar algum motivo.
    /// </summary>
    public static IReadOnlyList<string> ValidarPublicacao(IEnumerable<ParametroActuarial> usados, IReadOnlyDictionary<string, string>? motivos)
    {
        var erros = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        var avisos = new List<string>();
        foreach (var p in usados.Where(p => !Confirmado(p.Estado)))
        {
            if (motivos is null || !motivos.TryGetValue(p.Codigo, out var m) || string.IsNullOrWhiteSpace(m))
                erros[p.Codigo] = [$"{IlustrativoSemMotivo}: {p.Codigo} está {Estado(p.Estado)}; indique o motivo para publicar com ele."];
            else avisos.Add(Aviso(p));
        }
        if (erros.Count > 0)
            throw new ValidacaoException(IlustrativoSemMotivo,
                "Há parâmetros que não são oficiais nem calibrados sem motivo registado: o produto não é publicado.", erros);
        return avisos;
    }

    /// <summary>Avisos PARAMETRO_ILUSTRATIVO para uma lista de parâmetros usados (vazia se todos forem Oficial ou Calibrado).</summary>
    public static IReadOnlyList<string> Avisos(IEnumerable<ParametroActuarial> usados) =>
        usados.Where(p => !Confirmado(p.Estado)).Select(Aviso).ToList();

    private static string Aviso(ParametroActuarial p) =>
        $"{AvisoIlustrativo}: {p.Codigo} ({p.Descricao}) é um valor {Estado(p.Estado)}, ainda não confirmado pela NOSSA.";

    /// <summary>Pergunta à NOSSA para um parâmetro pendente.</summary>
    public static string Pergunta(ParametroActuarial p) =>
        $"{p.Descricao} Hoje usamos {Num(p.Valor)} {p.Unidade} ({Estado(p.Estado)}). Qual é o valor oficial e em que documento está?";

    public static string Num(decimal v) => v.ToString("0.######", CultureInfo.InvariantCulture);

    private static string Estado(EstadoParametro e) => e switch
    {
        EstadoParametro.Ilustrativo => "ilustrativo",
        EstadoParametro.Provisorio => "provisório",
        EstadoParametro.Calibrado => "calibrado",
        _ => "oficial"
    };

    private static string Intervalo(ParametroActuarial p) =>
        $"{(p.ValorMin is { } a ? Num(a) : "sem mínimo")} a {(p.ValorMax is { } b ? Num(b) : "sem máximo")}";
}
