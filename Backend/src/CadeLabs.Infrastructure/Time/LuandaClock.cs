using CadeLabs.Application.Interfaces;

namespace CadeLabs.Infrastructure.Time;

public class LuandaClock(TimeProvider timeProvider) : IClock
{
    private static readonly TimeZoneInfo Fuso = ResolverFuso();

    public DateTime AgoraUtc => timeProvider.GetUtcNow().UtcDateTime;

    public DateOnly Hoje => ParaDataLuanda(AgoraUtc);

    public DateOnly ParaDataLuanda(DateTime utc) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Fuso));

    public DateTime ParaUtc(DateOnly data, TimeOnly hora) =>
        TimeZoneInfo.ConvertTimeToUtc(data.ToDateTime(hora, DateTimeKind.Unspecified), Fuso);

    internal static TimeZoneInfo ResolverFuso()
    {
        foreach (var id in new[] { "Africa/Luanda", "W. Central Africa Standard Time" })
        {
            try { return TimeZoneInfo.FindSystemTimeZoneById(id); }
            catch (TimeZoneNotFoundException) { }
            catch (InvalidTimeZoneException) { }
        }
        // Sem base de dados de fusos (ex.: imagem mínima): Angola é UTC+1 fixo, sem hora de verão.
        return TimeZoneInfo.CreateCustomTimeZone("Africa/Luanda", TimeSpan.FromHours(1), "Luanda", "WAT");
    }
}
