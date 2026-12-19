using CadeLabs.Application.Auditoria;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Infrastructure.Persistence;
using CadeLabs.Infrastructure.Persistence.Seed;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CadeLabs.Tests;

/// <summary>Bases anteriores ao Anexo A: apólices arquivadas e papel do CHIRPS corrigido no arranque, uma só vez.</summary>
public class ModeloAnteriorTests : IAsyncLifetime
{
    private readonly ApiFactory _factory = new();
    public Task InitializeAsync() => _factory.SemearAsync();
    public Task DisposeAsync() { _factory.Dispose(); return Task.CompletedTask; }

    [Fact]
    public async Task ApoliceAntiga_FicaArquivada_ADoAnexoAMantemSe()
    {
        var (_, _, nova) = await _factory.EmitirDemoAsync(terminada: false);
        using var s = _factory.Services.CreateScope();
        var db = s.ServiceProvider.GetRequiredService<AppDbContext>();
        var antiga = new Apolice { Numero = "NS-2025-000001", ParcelaId = nova.ParcelaId, Cultura = Cultura.Amendoim, Estado = EstadoApolice.Activa, Capital = 1m, CondicoesJson = "{}", SnapshotRegrasJson = "{}" };
        db.Apolices.Add(antiga);
        await db.SaveChangesAsync();

        await ArquivoModeloAnteriorSeed.SeedAsync(db, default);
        await ArquivoModeloAnteriorSeed.SeedAsync(db, default);
        Assert.Equal(EstadoApolice.Arquivada, antiga.Estado);
        Assert.Equal(EstadoApolice.Activa, (await db.Apolices.AsNoTracking().SingleAsync(a => a.Id == nova.Id)).Estado);
        Assert.Contains("Activa → Arquivada", (await db.RegistosAuditoria.SingleAsync(r => r.Accao == AccoesAuditoria.ArquivarModeloAnterior)).Detalhe);
    }

    [Fact]
    public async Task ChirpsPrincipal_PassaAComparacaoEContingencia()
    {
        using var s = _factory.Services.CreateScope();
        var db = s.ServiceProvider.GetRequiredService<AppDbContext>();
        var chirps = await db.FontesDados.SingleAsync(f => f.Codigo == FontesObservacoesSeed.Chirps);
        Assert.Equal(PapelFonte.Contingencia, chirps.Papel);
        chirps.Papel = PapelFonte.Principal; // como nas bases anteriores
        foreach (var a in await db.AtribuicoesFonte.Where(a => a.FonteDadosId == chirps.Id).ToListAsync()) a.Papel = PapelFonte.Principal;
        await db.SaveChangesAsync();

        await FontesObservacoesSeed.SeedAsync(db, 0.05, default);
        Assert.Equal(PapelFonte.Contingencia, chirps.Papel);
        Assert.All(await db.AtribuicoesFonte.Where(a => a.FonteDadosId == chirps.Id).ToListAsync(), a => Assert.Equal(PapelFonte.Contingencia, a.Papel));
        var inamet = await db.FontesDados.SingleAsync(f => f.Codigo == FontesObservacoesSeed.Inamet);
        Assert.All(await db.AtribuicoesFonte.Where(a => a.Papel == PapelFonte.Principal).ToListAsync(), a => Assert.Equal(inamet.Id, a.FonteDadosId));
    }
}
