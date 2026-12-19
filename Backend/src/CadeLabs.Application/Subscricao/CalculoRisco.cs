using System.Text.Json;
using CadeLabs.Application.Calculators;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Parametros;
using CadeLabs.Domain.Catalogos;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;
using CadeLabs.Domain.Regras;

namespace CadeLabs.Application.Subscricao;

public interface ICalculoRisco
{
    /// <summary>Risco da referência no período (A.2). Lê da cache; se for novo, calcula e grava.</summary>
    Task<ResultadoRisco> CalcularAsync(ReferenciaClima referencia, Cultura cultura, PeriodoCobertura periodo, RegrasSeguro regras, CancellationToken ct);
}

/// <summary>
/// Cálculo de risco do Anexo A.2: série do período ano a ano, normal, credibilidade (completar com CHIRPS), consistência entre fontes e
/// taxa comercial nas condições-padrão. O cálculo em si está em <see cref="RiscoCalculator"/>.
/// </summary>
public class CalculoRisco(IRiscoRepository repositorio, ICamadasPiloto camadas, IUnitOfWork unitOfWork, IClock clock) : ICalculoRisco
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public async Task<ResultadoRisco> CalcularAsync(ReferenciaClima r, Cultura cultura, PeriodoCobertura periodo, RegrasSeguro regras, CancellationToken ct)
    {
        var versaoParametros = regras.Versao(cultura, r.Provincia);
        var versaoDados = r.LocalId is { } id ? $"INAMET {await repositorio.VersaoSerieAsync(id, ct)}; CHIRPS {camadas.VersaoChirps}" : $"CHIRPS {camadas.VersaoChirps}";
        if (await repositorio.GetAsync(r.Codigo, cultura, periodo.Chave, versaoParametros, versaoDados, ct) is { } guardado)
            return Ler(guardado)! with { Referencia = r };

        var res = await AvaliarAsync(r, periodo, regras, versaoParametros, versaoDados, ct);
        var risco = new RiscoLocalizacao
        {
            ReferenciaCodigo = r.Codigo, ReferenciaNome = r.Nome, ReferenciaTipo = r.Tipo, Provincia = r.Provincia, Cultura = cultura, Periodo = periodo.Chave,
            VersaoParametros = versaoParametros, VersaoDados = versaoDados, Estado = res.Estado, PerdaEsperada = res.Indicadores?.PerdaEsperada,
            DesvioPadrao = res.Indicadores?.DesvioPadrao, Frequencia = res.Indicadores?.Frequencia, NormalMm = res.Indicadores?.NormalMm,
            TaxaComercialPct = res.TaxaComercialPct, CalculadoEm = clock.AgoraUtc, ResultadoJson = JsonSerializer.Serialize(res, Json)
        };
        await repositorio.AddAsync(risco, ct);
        try { await unitOfWork.SaveChangesAsync(ct); }
        catch (ChaveDuplicadaException) { repositorio.Esquecer(risco); } // outro pedido gravou o mesmo resultado ao mesmo tempo
        return res;
    }

    public static ResultadoRisco? Ler(RiscoLocalizacao guardado) => JsonSerializer.Deserialize<ResultadoRisco>(guardado.ResultadoJson, Json);

    private async Task<ResultadoRisco> AvaliarAsync(ReferenciaClima r, PeriodoCobertura periodo, RegrasSeguro regras, string vp, string vd, CancellationToken ct)
    {
        decimal? Satelite(int ano, int mes) => camadas.ChuvaMensal(r.Latitude, r.Longitude, ano, mes);
        int ini = regras.SerieInicio, fim = regras.SerieFim;
        var celula = RiscoCalculator.AcumularMensal(Satelite, periodo, ini, fim, regras.FaltasMaxPct);

        IReadOnlyList<AcumuladoAno> serie;
        var completada = false;
        int completos;
        decimal faltas;
        if (r.LocalId is { } id)
        {
            var leituras = await repositorio.SerieDiariaAsync(id, new DateOnly(ini, 1, 1), new DateOnly(fim, 12, 31), ct);
            serie = RiscoCalculator.Acumular(leituras, periodo, ini, fim, regras.FaltasMaxPct);
            completos = serie.Count(a => a.Mm is not null);
            faltas = serie.Count == 0 ? 100m : 100m * serie.Sum(a => a.DiasEmFalta) / serie.Sum(a => a.DiasPeriodo);
            if (completos < regras.AnosMin || faltas > regras.FaltasMaxPct)
            {
                completada = true;
                serie = RiscoCalculator.Acumular(leituras, periodo, ini, fim, regras.FaltasMaxPct, Satelite, RiscoCalculator.FactorCalibracao(serie, celula));
            }
        }
        else
        {
            serie = celula;
            completos = serie.Count(a => a.Mm is not null);
            faltas = serie.Count == 0 ? 100m : 100m * (serie.Count - completos) / serie.Count;
        }

        var fontePrincipal = r.LocalId is null ? "CHIRPS (satélite), por não haver estação INAMET" : $"{r.Codigo} (estação {(r.Virtual ? "virtual" : "medida")})";
        var usados = serie.Count(a => a.Mm is not null);
        var (lambda, motivo) = regras.Lambda(usados, r.LocalId is null || completada || r.Virtual);
        var ind = usados < regras.AnosMin ? null : RiscoCalculator.Calcular(serie, regras.Tabela, regras.NormalInicio, regras.NormalFim);
        if (ind is null)
            return new(r, periodo.Chave, EstadoLocalizacao.DadosInsuficientes, null, lambda, motivo, completada, completos, Math.Round(faltas, 1),
                new(EstadoConfirmacao.Indisponivel, null, null, null, "Sem série principal suficiente."), null, fontePrincipal, vp, vd, serie,
                $"Há {usados} anos completos; são precisos {regras.AnosMin}.");

        var confirmacao = Confirmar(r, ind, celula, regras);
        var taxa = PremioCalculator.Calcular(100m, ind.PerdaEsperada, ind.DesvioPadrao, regras.Premio(lambda)).TaxaComercialPct;
        var estado = confirmacao.Estado == EstadoConfirmacao.Divergente ? EstadoLocalizacao.RevisaoTecnica
            : taxa > regras.V(CodigosParametros.TaxaComercialMaxPct) ? EstadoLocalizacao.AcimaTaxaMaxima : EstadoLocalizacao.Vendavel;
        var nota = completada ? $"Série da estação completada com CHIRPS ({completos} anos completos, {faltas:0.#} % de dias em falta)." : "";
        return new(r, periodo.Chave, estado, ind, lambda, motivo, completada, completos, Math.Round(faltas, 1), confirmacao, taxa, fontePrincipal, vp, vd, serie,
            estado == EstadoLocalizacao.RevisaoTecnica ? $"{confirmacao.Texto} {nota}".Trim() : nota);
    }

    /// <summary>Consistência (A.2 passo 6). Só uma estação tem segunda fonte: a célula CHIRPS no mesmo sítio.</summary>
    private static ConfirmacaoRisco Confirmar(ReferenciaClima r, IndicadoresRisco principal, IReadOnlyList<AcumuladoAno> celula, RegrasSeguro regras)
    {
        if (r.LocalId is null)
            return new(EstadoConfirmacao.Indisponivel, null, null, null, "Sem estação INAMET não há duas séries para comparar. Se houver um evento, um Operador confirma antes de pagar.");
        var outra = celula.Count(a => a.Mm is not null) < regras.AnosMin ? null : RiscoCalculator.Calcular(celula, regras.Tabela, regras.NormalInicio, regras.NormalFim);
        if (outra is null) return new(EstadoConfirmacao.Indisponivel, CatalogoFontes.Chirps, null, null, "O CHIRPS não tem anos suficientes para comparar.");
        var dif = Math.Round(RiscoCalculator.DiferencaPct(principal, outra), 1);
        var divergente = dif > regras.DiferencaPeMaxPct;
        return new(divergente ? EstadoConfirmacao.Divergente : EstadoConfirmacao.Confirmada, CatalogoFontes.Chirps, outra.PerdaEsperada, dif,
            $"CHIRPS (diferença de PE {dif:0.#} %; máximo {regras.DiferencaPeMaxPct:0.##} %).");
    }
}
