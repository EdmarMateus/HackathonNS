using System.Reflection;

namespace CadeLabs.Tests;

/// <summary>Falso mínimo por DispatchProxy: só os métodos que o teste responde; os outros falham alto.</summary>
public class Falso<T> : DispatchProxy where T : class
{
    private Func<string, object?[], object?>? _responder;
    public static T Criar(Func<string, object?[], object?> responder)
    {
        var p = Create<T, Falso<T>>();
        ((Falso<T>)(object)p)._responder = responder;
        return p;
    }
    protected override object? Invoke(MethodInfo? metodo, object?[]? args) =>
        _responder!(metodo!.Name, args ?? []) ?? throw new NotSupportedException($"{typeof(T).Name}.{metodo.Name} não é usado neste teste.");
}
