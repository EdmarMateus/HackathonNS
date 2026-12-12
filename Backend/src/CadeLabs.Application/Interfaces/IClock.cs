namespace CadeLabs.Application.Interfaces;

/// <summary>Relógio do negócio, no fuso de Angola (Africa/Luanda, UTC+1).</summary>
public interface IClock
{
    DateTime AgoraUtc { get; }

    /// <summary>Data de hoje em Luanda.</summary>
    DateOnly Hoje { get; }

    /// <summary>Converte um instante UTC na data de Luanda.</summary>
    DateOnly ParaDataLuanda(DateTime utc);

    /// <summary>Instante UTC correspondente a uma data e hora de Luanda.</summary>
    DateTime ParaUtc(DateOnly data, TimeOnly hora);
}
