using CadeLabs.Application.Interfaces;

namespace CadeLabs.Tests;

/// <summary>Relógio de teste com "hoje" fixo e fuso UTC+1.</summary>
public class RelogioFixo(DateOnly hoje) : IClock
{
    public DateTime AgoraUtc => hoje.ToDateTime(new TimeOnly(11, 0), DateTimeKind.Utc);
    public DateOnly Hoje => hoje;
    public DateOnly ParaDataLuanda(DateTime utc) => DateOnly.FromDateTime(utc.AddHours(1));
    public DateTime ParaUtc(DateOnly data, TimeOnly hora) => DateTime.SpecifyKind(data.ToDateTime(hora).AddHours(-1), DateTimeKind.Utc);
}
