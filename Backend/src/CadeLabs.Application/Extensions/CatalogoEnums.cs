using CadeLabs.Application.DTOs.Response;
using CadeLabs.Domain.Enums;

namespace CadeLabs.Application.Extensions;

/// <summary>
/// Todos os enums do domínio, com o valor (o texto que a API aceita e devolve) e o rótulo [Description].
/// Lidos por reflexão: um enum novo no domínio aparece sem lista à mão.
/// </summary>
public static class CatalogoEnums
{
    private static readonly Lazy<IReadOnlyDictionary<string, IReadOnlyList<OpcaoResponse>>> Cache = new(() =>
        typeof(PapelFonte).Assembly.GetExportedTypes()
            .Where(t => t.IsEnum)
            .OrderBy(t => t.Name, StringComparer.Ordinal)
            .ToDictionary(t => t.Name, Opcoes, StringComparer.OrdinalIgnoreCase));

    public static IReadOnlyDictionary<string, IReadOnlyList<OpcaoResponse>> Todos => Cache.Value;

    public static IReadOnlyList<OpcaoResponse>? Obter(string nome) => Todos.GetValueOrDefault(nome);

    private static IReadOnlyList<OpcaoResponse> Opcoes(Type tipo) =>
        Enum.GetValues(tipo).Cast<Enum>().Select(v => new OpcaoResponse(v.ToString(), v.GetDescription())).ToList();
}
