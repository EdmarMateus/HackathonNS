using CadeLabs.Application.Interfaces;

namespace CadeLabs.Application.Subscricao;

public interface IDataSubscricao
{
    /// <summary>Dia em que se avalia a janela de vendas: hoje, salvo numa demonstração.</summary>
    DateOnly Hoje { get; }
    /// <summary>Modo demonstração: a proposta e a apólice nascem com a marca DEMO.</summary>
    bool Demonstracao { get; }
    /// <summary>Só para os cenários [DEMO]: subscreve como se fosse este dia, para haver coberturas já terminadas.</summary>
    IDisposable Simular(DateOnly dia, bool demonstracao = false);
}

public class DataSubscricao(IClock clock) : IDataSubscricao
{
    private DateOnly? _simulada;
    public DateOnly Hoje => _simulada ?? clock.Hoje;
    public bool Demonstracao { get; private set; }

    public IDisposable Simular(DateOnly dia, bool demonstracao = false)
    {
        (_simulada, Demonstracao) = (dia, demonstracao);
        return new Repor(this);
    }

    private sealed class Repor(DataSubscricao dono) : IDisposable
    {
        public void Dispose() => (dono._simulada, dono.Demonstracao) = (null, false);
    }
}
