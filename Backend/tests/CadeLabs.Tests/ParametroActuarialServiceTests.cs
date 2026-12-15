using CadeLabs.Application.Auditoria;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.Parametros;
using CadeLabs.Application.Services;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Infrastructure.Persistence.Seed;

namespace CadeLabs.Tests;

public class ParametroActuarialServiceTests
{
    [Fact]
    public void Seed_TemOsCincoCriteriosDoGate_Provisorios()
    {
        var p = ParametrosActuariaisSeed.Iniciais;
        Assert.Equal(CodigosParametros.Gate.Order(), p.Select(x => x.Codigo).Order());
        Assert.All(p, x => Assert.Equal((EstadoParametro.Provisorio, EscopoParametro.Global, 1), (x.Estado, x.Escopo, x.Versao)));
        Assert.All(p, x => Assert.False(string.IsNullOrWhiteSpace(x.Justificacao)));
        Assert.All(p, x => Assert.Null(x.Incerteza));
    }

    [Fact]
    public async Task Alterar_SobeAVersao_EAuditaAntesEDepois()
    {
        var repo = new FontesObservacoesFalsos();
        repo.Parametros.AddRange(ParametrosActuariaisSeed.Iniciais);
        var aud = new AuditoriaFalsa();
        var s = new ParametroActuarialService(repo, aud, new ActorFalso(), new UnitOfWorkFalso());

        var r = await s.AlterarAsync(CodigosParametros.GateEamMaxMm,
            new AlterarParametroRequest(8.0m, EstadoParametro.Calibrado, null, null, "NOSSA", "Acta 3", null, null, "Calibrado com 2 épocas.",
                Metodo: "EAM contra estações INAMET", PeriodoInicio: new DateOnly(2024, 10, 1), PeriodoFim: new DateOnly(2026, 4, 30)), CancellationToken.None);

        Assert.Equal((8.0m, EstadoParametro.Calibrado, 2, "NOSSA"), (r.Valor, r.Estado, r.Versao, r.AprovadoPor));
        var d = aud.Registos.Single(x => x.Accao == AccoesAuditoria.AlterarParametroActuarial).Detalhe;
        Assert.Contains("Antes: 10", d);
        Assert.Contains("Depois: 8", d);
        Assert.Contains("Calibrado com 2 épocas.", d);

        var e = await Assert.ThrowsAsync<ValidacaoException>(() =>
            s.AlterarAsync(CodigosParametros.GateEamMaxMm, new AlterarParametroRequest(7m, null, null, null, null, null, null, null, ""), CancellationToken.None));
        Assert.Equal("MOTIVO_OBRIGATORIO", e.Codigo);
    }
}
