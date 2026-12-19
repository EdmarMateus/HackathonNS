using CadeLabs.Application.Calculators;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Parametros;
using CadeLabs.Domain.Interfaces;
using CadeLabs.Domain.Regras;

namespace CadeLabs.Application.Subscricao;

public interface ISinalGgpnService
{
    /// <summary>Compara o evento do INAMET com as leituras do GGPN do período da apólice, até <paramref name="ate"/>.</summary>
    Task<SinalGgpn> AvaliarAsync(CondicoesApolice condicoes, DateOnly ate, TipoEventoIndice? evento, CancellationToken ct);
    /// <summary>Enquanto o INAMET não permite dizer que nível há: as últimas leituras do GGPN, sem comparar.</summary>
    SinalGgpn PorDeterminar(CondicoesApolice condicoes);
}

/// <summary>Sinal GGPN (A.5): confirma ou contradiz o nível do INAMET. Nunca muda o valor.</summary>
public class SinalGgpnService(ICamadasPiloto camadas, IParametroActuarialRepository parametros, IClock clock) : ISinalGgpnService
{
    public SinalGgpn PorDeterminar(CondicoesApolice c) =>
        SinalGgpnCalculator.PorDeterminar(camadas.Agroclima(c.Parcela.Latitude, c.Parcela.Longitude), "Ainda não há evento do INAMET determinado para confirmar.");

    public async Task<SinalGgpn> AvaliarAsync(CondicoesApolice c, DateOnly ate, TipoEventoIndice? evento, CancellationToken ct)
    {
        var p = await LeitorParametros.ObterAsync(parametros, CodigosParametros.Sinal, clock.Hoje, ct);
        var l = new LimiaresSinalGgpn(p[CodigosParametros.SinalSpiSeca].Valor, p[CodigosParametros.SinalSpiExcesso].Valor, p[CodigosParametros.SinalPctSeca].Valor,
            p[CodigosParametros.SinalPctExcesso].Valor, p[CodigosParametros.SinalNdviBaixo].Valor);
        return SinalGgpnCalculator.Avaliar(evento, SinalGgpnCalculator.DoPeriodo(camadas.Agroclima(c.Parcela.Latitude, c.Parcela.Longitude), c.PeriodoInicio, ate), l);
    }
}
