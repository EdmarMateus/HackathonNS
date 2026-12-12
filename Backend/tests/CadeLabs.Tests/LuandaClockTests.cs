using CadeLabs.Infrastructure.Time;

namespace CadeLabs.Tests;

public class LuandaClockTests
{
    private sealed class TempoFixo(DateTimeOffset agora) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => agora;
    }

    [Fact]
    public void Hoje_EmLuandaJaEDiaSeguinteDepoisDas23hUtc()
    {
        var clock = new LuandaClock(new TempoFixo(new DateTimeOffset(2026, 12, 11, 23, 30, 0, TimeSpan.Zero)));
        Assert.Equal(new DateOnly(2026, 12, 12), clock.Hoje);
    }

    [Fact]
    public void ParaUtc_SubtraiUmaHora()
    {
        var clock = new LuandaClock(TimeProvider.System);
        var utc = clock.ParaUtc(new DateOnly(2026, 10, 16), new TimeOnly(9, 0));

        Assert.Equal(new DateTime(2026, 10, 16, 8, 0, 0, DateTimeKind.Utc), utc);
        Assert.Equal(DateTimeKind.Utc, utc.Kind);
        Assert.Equal(new DateOnly(2026, 10, 16), clock.ParaDataLuanda(utc));
    }
}
