using CadeLabs.Application.Trabalhos;
using CadeLabs.Domain.Enums;
using CadeLabs.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CadeLabs.Tests;

/// <summary>
/// Conduz a fila de trabalhos à mão até não sobrar nada pronto nem por repetir. Sem dependência de tempo: uma repetição com
/// espera (falha transitória sob carga) é trazida para agora em vez de se esperar por ela, e um trabalho reclamado e
/// abandonado volta a estar disponível. Falha com a mensagem do trabalho se algum ficar por concluir.
/// </summary>
public static class FilaTeste
{
    public static async Task CorrerTudoAsync(IServiceProvider servicos, int rondas = 40)
    {
        var motor = servicos.GetRequiredService<MotorTrabalhos>();
        for (var i = 0; i < rondas; i++)
        {
            var ids = await motor.ReclamarAsync(10, default);
            if (ids.Count > 0)
            {
                foreach (var id in ids) await motor.ExecutarAsync(id, default);
                continue;
            }
            using var scope = servicos.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var adiados = await db.Trabalhos.Where(t => t.Estado == EstadoTrabalho.Pendente || t.Estado == EstadoTrabalho.EmCurso).ToListAsync();
            if (adiados.Count == 0) return;
            foreach (var t in adiados) { t.ProximaTentativa = null; if (t.Estado == EstadoTrabalho.EmCurso) t.BloqueadoAte = DateTime.UnixEpoch; }
            await db.SaveChangesAsync();
        }
        using var fim = servicos.CreateScope();
        var restantes = await fim.ServiceProvider.GetRequiredService<AppDbContext>().Trabalhos.AsNoTracking()
            .Where(t => t.Estado == EstadoTrabalho.Pendente || t.Estado == EstadoTrabalho.EmCurso)
            .Select(t => $"{t.Tipo} {t.Estado}: {t.Mensagem}").ToListAsync();
        Assert.True(restantes.Count == 0, "Trabalhos por concluir: " + string.Join("; ", restantes));
    }
}
