using CadeLabs.Application.Calculators;
using CadeLabs.Application.Configuracao;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Parametros;
using CadeLabs.Application.Subscricao;
using CadeLabs.Domain.Catalogos;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;

namespace CadeLabs.Application.Services;

public interface IFontesDeDadosService
{
    Task<FontesDeDadosResponse> ListAsync(CancellationToken ct);
    /// <summary>INAMET × CHIRPS na estação: acumulado do período por ano e diferença de perda esperada.</summary>
    Task<InametChirpsResponse> CompararAsync(string estacao, Cultura cultura, CancellationToken ct);
}

/// <summary>Ecrã "Fontes de dados" (/nossa/clima): junta o que já está gravado. Não altera dados nem chama fontes externas.</summary>
public class FontesDeDadosService(IRiscoRepository riscos, ICamadasPiloto camadas, IFonteDadosRepository fontes, IDadosQualidadeRepository dados,
    IReferenciaService referencias, ICalculoRisco calculo, IParametroActuarialRepository parametros, OpcoesFontesExternas externas, IClock clock) : IFontesDeDadosService
{
    public async Task<FontesDeDadosResponse> ListAsync(CancellationToken ct)
    {
        var resumo = (await riscos.ResumoSeriesAsync(ct)).ToDictionary(r => r.LocalId);
        var inamet = (await riscos.EstacoesComSerieAsync(ct)).Where(e => resumo.ContainsKey(e.Id)).Select(e =>
        {
            var r = resumo[e.Id];
            var dias = r.Ultima.DayNumber - r.Primeira.DayNumber + 1;
            return new EstacaoInametResponse(e.Codigo, ReferenciaService.Nome(e), e.Provincia, e.Provincia?.GetDescription() ?? "Sem província", e.Virtual,
                r.Primeira, r.Ultima, r.Registos, r.DiasValidos, Math.Round(100m * r.DiasValidos / dias, 1, MidpointRounding.AwayFromZero));
        }).OrderBy(e => e.ProvinciaNome).ThenBy(e => e.Virtual).ThenBy(e => e.Nome).ToList();
        return new(inamet, camadas.CamadasGgpn, await ExternasAsync(ct), clock.AgoraUtc);
    }

    private async Task<IReadOnlyList<FonteExternaResponse>> ExternasAsync(CancellationToken ct)
    {
        var lista = await fontes.ListAsync(ct);
        var ingestoes = await dados.UltimaIngestaoPorFonteAsync(ct);
        DateTime? Ultima(params string[] codigos) => lista.Where(f => codigos.Contains(f.Codigo) && ingestoes.ContainsKey(f.Id))
            .Select(f => (DateTime?)ingestoes[f.Id]).Max();
        static FonteExternaResponse R(string codigo, string nome, string papel, string serve, EstadoAdaptador e, DateTime? em, string? serie, string detalhe) =>
            new(codigo, nome, papel, serve, e, e.GetDescription(), em, serie, detalhe);

        var (versao, ini, fim) = (camadas.VersaoChirps, camadas.AnosChirps.Inicio, camadas.AnosChirps.Fim);
        var era5 = lista.FirstOrDefault(f => f.Codigo == CatalogoFontes.Era5);
        var ultimaEra5 = Ultima(CatalogoFontes.Era5);
        var (estado, detalhe) = !externas.Era5Activo ? (EstadoAdaptador.Indisponivel, "O adaptador existe, mas está desligado neste servidor (FontesExternas:Era5Activo).")
            : era5 is not { Activa: true } ? (EstadoAdaptador.Indisponivel, "A fonte não está activa na base de dados.")
            : ultimaEra5 is null ? (EstadoAdaptador.SemDados, "Adaptador ligado. Só extrai dados para as estações de apólices activas.")
            : (EstadoAdaptador.Ligado, $"Extracção automática a cada {externas.Era5IntervaloMinutos} minutos, para as estações de apólices activas.");
        return
        [
            R(CatalogoFontes.Chirps, "CHIRPS (satélite)", "Complementar", "Testes históricos, preencher lacunas e comparar com o INAMET.", EstadoAdaptador.Ligado,
                Ultima(CatalogoFontes.Chirps, CatalogoFontes.ChirpsPentadas), $"{ini} a {fim}, por mês, versão {versao}",
                "A série histórica vem pré-processada com a aplicação; a data da última extracção é a das leituras gravadas na base."),
            R(CatalogoFontes.Era5, "ERA5 / Copernicus", "Contingência", "Reanálise e verificação de consistência quando o INAMET falha.", estado, ultimaEra5, null, detalhe)
        ];
    }

    public async Task<InametChirpsResponse> CompararAsync(string estacao, Cultura cultura, CancellationToken ct)
    {
        if (!CatalogoCulturas.Suportada(cultura)) throw new ValidacaoException("CULTURA_NAO_ACTIVA", "cultura", $"{cultura.GetDescription()} não faz parte do piloto.");
        var e = (await riscos.EstacoesComSerieAsync(ct)).FirstOrDefault(x => string.Equals(x.Codigo, estacao, StringComparison.OrdinalIgnoreCase))
            ?? throw new NotFoundException("Estação do INAMET sem série ou inexistente.");
        var regras = await RegrasSeguro.LerAsync(parametros, clock.Hoje, ct);
        if (e.Provincia is not { } p || regras.Periodo(cultura, p) is not { } d)
            throw new ValidacaoException("CULTURA_SEM_PARAMETROS", "cultura", $"Não há período de cobertura de {cultura.GetDescription().ToLowerInvariant()} nesta província.");

        int ini = regras.SerieInicio, fim = regras.SerieFim;
        // Só leituras da estação: a série do cálculo pode estar completada com CHIRPS e a comparação deixava de ser entre fontes.
        var inamet = RiscoCalculator.Acumular(await riscos.SerieDiariaAsync(e.Id, new(ini, 1, 1), new(fim, 12, 31), ct), d.Periodo, ini, fim, regras.FaltasMaxPct);
        var chirps = RiscoCalculator.AcumularMensal((ano, mes) => camadas.ChuvaMensal(e.Latitude, e.Longitude, ano, mes), d.Periodo, ini, fim, regras.FaltasMaxPct)
            .ToDictionary(a => a.Ano, a => a.Mm);
        var risco = await calculo.CalcularAsync(referencias.DaEstacao(e, p, 0, "Estação com série."), cultura, d.Periodo, regras, ct);
        var c = risco.Confirmacao;
        static decimal? Pct(decimal? fraccao) => fraccao is { } v ? Math.Round(v * 100m, 2, MidpointRounding.AwayFromZero) : null;
        static decimal? Mm(decimal? v) => v is { } x ? Arredondamento.Mm(x) : null;
        return new(e.Codigo, ReferenciaService.Nome(e), e.Virtual, cultura, cultura.GetDescription(), d.Periodo.Chave,
            inamet.Select(a => new AcumuladoFontesResponse(a.Ano, Mm(a.Mm), Mm(chirps.GetValueOrDefault(a.Ano)))).ToList(),
            Pct(risco.Indicadores?.PerdaEsperada), Pct(c.PerdaEsperada), c.DiferencaPct, regras.DiferencaPeMaxPct,
            c.Estado switch
            {
                EstadoConfirmacao.Confirmada => EstadoConfirmacaoFontes.Consistentes,
                EstadoConfirmacao.Divergente => EstadoConfirmacaoFontes.Divergentes,
                _ => EstadoConfirmacaoFontes.SemComparacao
            },
            c.Texto + (risco.SerieCompletada ? " A série do INAMET tem falhas e foi completada com CHIRPS no cálculo da PE." : ""));
    }
}
