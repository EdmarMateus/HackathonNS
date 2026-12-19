using CadeLabs.Application.Interfaces;

namespace CadeLabs.Application.Subscricao;

public interface IDataSubscricao
{
    /// <summary>Dia em que se avalia a janela de vendas: hoje, salvo numa demonstração.</summary>
    DateOnly Hoje { get; }
    /// <summary>Só para os cenários [DEMO]: subscreve como se fosse este dia, para haver coberturas já terminadas.</summary>
    IDisposable Simular(DateOnly dia);
}

public class DataSubscricao(IClock clock) : IDataSubscricao
{
    private DateOnly? _simulada;
    public DateOnly Hoje => _simulada ?? clock.Hoje;

    public IDisposable Simular(DateOnly dia)
    {
        _simulada = dia;
        return new Repor(this);
    }

    private sealed class Repor(DataSubscricao dono) : IDisposable
    {
        public void Dispose() => dono._simulada = null;
    }
}
