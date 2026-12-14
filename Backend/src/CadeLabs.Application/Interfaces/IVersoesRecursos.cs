namespace CadeLabs.Application.Interfaces;

/// <summary>Versão de cada recurso em cache (catálogos, mapa). Invalidar muda a versão e a cache antiga deixa de servir.</summary>
public interface IVersoesRecursos
{
    public const string Catalogos = "catalogos";
    public const string Mapa = "mapa";
    long Versao(string recurso);
    void Invalidar(params string[] recursos);
}

/// <summary>Contadores em memória (um processo). Num cenário com várias instâncias, a cache expira pelo tempo.</summary>
public class VersoesRecursos : IVersoesRecursos
{
    private readonly Dictionary<string, long> _versoes = [];
    private readonly object _lock = new();
    public long Versao(string recurso) { lock (_lock) return _versoes.GetValueOrDefault(recurso); }
    public void Invalidar(params string[] recursos) { lock (_lock) foreach (var r in recursos) _versoes[r] = _versoes.GetValueOrDefault(r) + 1; }
}
