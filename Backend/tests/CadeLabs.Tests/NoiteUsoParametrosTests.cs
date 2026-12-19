using CadeLabs.Application.Parametros;
using CadeLabs.Application.Services;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Infrastructure.Persistence.Seed;

namespace CadeLabs.Tests;

/// <summary>T1 da noite: as versões dos parâmetros usados ficam registadas e os Ilustrativos geram PARAMETRO_ILUSTRATIVO.</summary>
public class NoiteUsoParametrosTests
{
    private static (ParametroActuarialService S, FontesObservacoesFalsos Repo) Novo()
    {
        var repo = new FontesObservacoesFalsos();
        repo.Parametros.AddRange(ParametrosActuariaisSeed.Iniciais);
        repo.Parametros.AddRange(ParametrosActuariaisSeed.Catalogo);
        repo.Parametros.AddRange(ParametrosActuariaisSeed.AnexoA);
        return (new ParametroActuarialService(repo, new AuditoriaFalsa(), new ActorFalso(), new UnitOfWorkFalso(), new RelogioFixo(new DateOnly(2026, 12, 16))), repo);
    }

    [Fact]
    public async Task CodigosDoPremio_ExistemNoSeed_EDaoAvisoIlustrativo()
    {
        var (s0, _) = Novo(); CadeLabs.Application.Interfaces.IParametroActuarialService s = s0;
        var usados = await s.EmVigorAsync(CodigosParametros.Premio, default);
        Assert.Equal(CodigosParametros.Premio.Count, usados.Count);
        var avisos = await s.AvisosAsync(CodigosParametros.Premio, default);
        Assert.NotEmpty(avisos);
        Assert.All(avisos, a => Assert.StartsWith(RegrasParametro.AvisoIlustrativo, a));
    }

    [Fact]
    public async Task Apolice_RegistaVersoes_ESnapshotGuardaVersaoEEstado()
    {
        var (s, repo) = Novo();
        var id = Guid.NewGuid();
        var usados = await s.EmVigorAsync(CodigosParametros.Premio, default);
        await s.RegistarUsoAsync(TipoEntidadeParametro.Apolice, id, usados, null, default);
        Assert.Equal(usados.Count, repo.Ligacoes.Count(l => l.EntidadeId == id));

        var json = SnapshotRegras.Criar(null, usados, DateTime.UtcNow).ToJson();
        var lido = SnapshotRegras.Ler(json);
        Assert.Equal(usados.Count, lido.Parametros.Count);
        Assert.All(lido.Parametros, p => Assert.Equal(usados.Single(u => u.Codigo == p.Codigo).Versao, p.Versao));
        Assert.Equal(usados.Count(u => !RegrasParametro.Confirmado(u.Estado)), lido.Avisos().Count);
        Assert.Empty(SnapshotRegras.Ler("{}").Avisos());
    }
}
