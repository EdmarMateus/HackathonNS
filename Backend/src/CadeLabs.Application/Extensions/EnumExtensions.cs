using System.ComponentModel;
using System.Reflection;
using CadeLabs.Application.DTOs.Response;

namespace CadeLabs.Application.Extensions;

public static class EnumExtensions
{
    public static string GetDescription(this Enum value)
    {
        var field = value.GetType().GetField(value.ToString());
        var attribute = field?.GetCustomAttribute<DescriptionAttribute>();
        return attribute?.Description ?? value.ToString();
    }

    public static IReadOnlyList<OpcaoResponse> ToOpcoes<TEnum>() where TEnum : struct, Enum =>
        typeof(TEnum)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Select(field => (TEnum)field.GetValue(null)!)
            .Where(value => Convert.ToInt32(value) != 0)
            .ToOpcoes();

    public static IReadOnlyList<OpcaoResponse> ToOpcoes<TEnum>(this IEnumerable<TEnum> valores) where TEnum : struct, Enum =>
        valores.Select(value => new OpcaoResponse(value.ToString(), value.GetDescription())).ToList();
}
