using System.Globalization;
using CadeLabs.Application.Calculators;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Parametros;
using CadeLabs.Application.Seguranca;
using CadeLabs.Application.Subscricao;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;

namespace CadeLabs.Application.Services;

public interface IClimaMensalService
{
    /// <summary>Chuva mensal típica e época de sementeira da parcela, para a cultura pedida ou a da parcela.</summary>
    Task<ClimaMensalResponse> ObterAsync(Guid parcelaId, Cultura? cultura, CancellationToken ct);
}

/// <summary>Gráfico "Chuva ao longo do ano" da parcela e da simulação. Só mostra: nada daqui entra no prémio nem na indemnização.</summary>
public class ClimaMensalService(IParcelaRepository parcelas, IAcessoDadosService acesso, IReferenciaService referencias, IRiscoRepository riscos, ICamadasPiloto camadas,
    IParametroActuarialRepository parametros, IClock clock) : IClimaMensalService
{
    public const string PorMarcar = "PARCELA_POR_MARCAR";
    private const int PrimeiroMes = 9; // o ano agrícola inteiro, com as chuvas ao centro
    private static readonly string[] Nomes = ["Janeiro", "Fevereiro", "Março", "Abril", "Maio", "Junho", "Julho", "Agosto", "Setembro", "Outubro", "Novembro", "Dezembro"];

    public async Task<ClimaMensalResponse> ObterAsync(Guid parcelaId, Cultura? pedida, CancellationToken ct)
    {
        await acesso.ExigirAsync(RecursoProtegido.Parcela, parcelaId, ct);
        var p = await parcelas.GetByIdAsync(parcelaId, ct) ?? throw new NotFoundException("Parcela não encontrada.");
        if (p is not { Latitude: { } lat, Longitude: { } lon, Provincia: { } provincia }) throw new ConflitoException(PorMarcar, "Marque primeiro a parcela no mapa.");
        var cultura = pedida ?? p.Cultura;
        if (!Enum.IsDefined(cultura)) throw new ValidacaoException("CULTURA_INVALIDA", "cultura", "Cultura desconhecida.");

        var regras = await RegrasSeguro.LerAsync(parametros, clock.Hoje, ct);
        int ini = regras.NormalInicio, fim = regras.NormalFim;
        var r = await referencias.EscolherAsync(lat, lon, provincia, regras, ct);
        // O início das chuvas precisa de chuva diária: sem estação de referência usa-se a mais próxima da província, e diz-se qual e a que distância.
        var estacao = r.EhEstacao ? r : (await riscos.EstacoesComSerieAsync(ct)).Where(e => e.Provincia == provincia)
            .Select(e => referencias.DaEstacao(e, provincia, DistanciaCalculator.Km(lat, lon, e.Latitude, e.Longitude), "")).MinBy(e => e.DistanciaKm);
        var diaria = estacao?.LocalId is { } id ? await riscos.SerieDiariaAsync(id, new(ini, 1, 1), new(fim + 1, 12, 31), ct) : new Dictionary<DateOnly, decimal>();

        var meses = Enumerable.Range(0, 12).Select(i => (PrimeiroMes - 1 + i) % 12 + 1).Select(m =>
        {
            var (mm, anos) = ClimaMensalCalculator.P50((a, x) => r.EhEstacao ? ClimaMensalCalculator.TotalDoMes(diaria, a, x, regras.FaltasMaxPct) : camadas.ChuvaMensal(r.Latitude, r.Longitude, a, x), m, ini, fim);
            return new MesChuvaResponse(m, Nomes[m - 1], mm is { } v ? Arredondamento.Mm(v) : null, anos);
        }).ToList();

        // Onde a cultura não se segura (solo não apto) não se aconselha a semear.
        var segura = CulturasDaProvincia.Com(camadas, provincia, regras.AptidaoProvinciaMinPct).Contains(cultura) ? regras.Periodo(cultura, provincia) : null;
        IntervaloDatasResponse? cobertura = null;
        EpocaSementeiraResponse? epoca = null;
        if (segura is { Periodo: var periodo })
        {
            var datas = periodo.ProximoAVenda(clock.Hoje, regras.FechoDias);
            cobertura = new(datas.Inicio, datas.Fim);
            if (estacao is not null && ClimaMensalCalculator.InicioTipico(diaria, ini, fim, regras.AnosMin, regras.FaltasMaxPct) is { } t)
            {
                var outubro = new DateOnly(datas.Inicio.Year, 10, 1);
                int media = Dias(t.MediaDias), desvio = Dias(t.DesvioDias);
                epoca = new(outubro.AddDays(Math.Max(0, media - desvio)), outubro.AddDays(media + desvio), outubro.AddDays(media), desvio, t.Anos, estacao.Nome, estacao.Virtual, estacao.DistanciaKm);
            }
        }
        return new(p.Id, cultura, cultura.GetDescription(), r.Nome, ini, fim, meses, cobertura, epoca, Frases(meses, cultura, segura is not null, epoca));
    }

    private static int Dias(decimal v) => (int)Math.Round(v, MidpointRounding.AwayFromZero);

    /// <summary>Duas frases tiradas dos números do gráfico.</summary>
    internal static IReadOnlyList<string> Frases(IReadOnlyList<MesChuvaResponse> meses, Cultura cultura, bool segura, EpocaSementeiraResponse? e)
    {
        var nome = cultura.GetDescription().ToLowerInvariant();
        var maior = meses.Where(m => m.P50Mm is not null).MaxBy(m => m.P50Mm);
        return
        [
            maior is null ? "Não há dados de chuva que cheguem para este lugar." : $"O mês que costuma ter mais chuva é {maior.Nome}: em metade dos anos chove {maior.P50Mm!.Value.ToMm()} ou mais.",
            !segura ? $"Nesta província não se segura {nome}, por isso não indicamos época para semear."
                : e is null ? "Ainda não há chuva diária que chegue para dizer quando começam as chuvas."
                : $"As chuvas começam, em média, a {Dia(e.Media)}: a melhor época para semear {nome} vai de {Dia(e.Inicio)} a {Dia(e.Fim)}."
        ];
    }

    private static string Dia(DateOnly d) => string.Create(CultureInfo.InvariantCulture, $"{d.Day} de {Nomes[d.Month - 1]}");
}
