using System.Globalization;
using CadeLabs.Application.Calculators;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Parametros;
using CadeLabs.Application.Seguranca;
using CadeLabs.Application.Subscricao;
using CadeLabs.Domain.Entities;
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
        var estacoes = await riscos.EstacoesComSerieAsync(ct);
        var estacao = r.EhEstacao ? r : estacoes.Where(e => e.Provincia == provincia)
            .Select(e => referencias.DaEstacao(e, provincia, DistanciaCalculator.Km(lat, lon, e.Latitude, e.Longitude), "")).MinBy(e => e.DistanciaKm);
        var diaria = estacao?.LocalId is { } id ? await riscos.SerieDiariaAsync(id, new(ini, 1, 1), new(fim + 1, 12, 31), ct) : new Dictionary<DateOnly, decimal>();

        var totais = new Dictionary<(int, int), decimal?>();
        decimal? TotalDoMes(int a, int m)
        {
            if (!totais.TryGetValue((a, m), out var v))
                totais[(a, m)] = v = r.EhEstacao ? ClimaMensalCalculator.TotalDoMes(diaria, a, m, regras.FaltasMaxPct) : camadas.ChuvaMensal(r.Latitude, r.Longitude, a, m);
            return v;
        }

        var meses = Enumerable.Range(0, 12).Select(i => (PrimeiroMes - 1 + i) % 12 + 1).Select(m =>
        {
            var (mm, anos) = ClimaMensalCalculator.P50(TotalDoMes, m, ini, fim);
            return new MesChuvaResponse(m, Nomes[m - 1], mm is { } v ? Arredondamento.Mm(v) : null, anos);
        }).ToList();

        // Onde a cultura não se segura (solo não apto) não se aconselha a semear.
        var segura = CulturasDaProvincia.Com(camadas, provincia, regras.AptidaoProvinciaMinPct).Contains(cultura) ? regras.Periodo(cultura, provincia) : null;
        IntervaloDatasResponse? cobertura = null;
        EpocaSementeiraResponse? epoca = null;
        AguaCulturaResponse? agua = null;
        if (segura is { Periodo: var periodo })
        {
            var datas = periodo.ProximoAVenda(clock.Hoje, regras.FechoDias);
            cobertura = new(datas.Inicio, datas.Fim);
            agua = Agua(regras, cultura, TotalDoMes, cobertura, p);
            if (estacao is not null && ClimaMensalCalculator.InicioTipico(diaria, ini, fim, regras.AnosMin, regras.FaltasMaxPct) is { } t)
            {
                var outubro = new DateOnly(datas.Inicio.Year, 10, 1);
                int media = Dias(t.MediaDias), desvio = Dias(t.DesvioDias);
                epoca = new(outubro.AddDays(Math.Max(0, media - desvio)), outubro.AddDays(media + desvio), outubro.AddDays(media), desvio, t.Anos, estacao.Nome, estacao.Virtual, estacao.DistanciaKm)
                    { Longe = !r.EhEstacao };
            }
        }
        return new(p.Id, cultura, cultura.GetDescription(), r.Nome, ini, fim, meses, cobertura, epoca, Frases(meses, cultura, segura is not null, epoca))
            { Agua = agua, AvisoLocal = AvisoLocal(p.Municipio, estacoes, lat, lon, regras.RaioEstacaoKm) };
    }

    private static AguaCulturaResponse? Agua(RegrasSeguro regras, Cultura cultura, Func<int, int, decimal?> totalDoMes, IntervaloDatasResponse cobertura, Parcela p)
    {
        if (regras.Agua(cultura) is not { Necessidade: var n, Origem: var origem }) return null;
        ChuvaNoCiclo? Avaliar(DateOnly d) => AguaCulturaCalculator.Avaliar(totalDoMes, d, n, regras.NormalInicio, regras.NormalFim, regras.AnosMin);
        if (Avaliar(cobertura.Inicio) is not { } principal) return null;
        var epocas = AguaCulturaCalculator.Datas(cobertura.Inicio.Year).Select(Avaliar).Where(e => e is not null).Select(e => e!).ToList();
        EpocaAguaResponse Resposta(ChuvaNoCiclo e) => new(e.Sementeira, e.Colheita, Arredondamento.Mm(e.TotalMm), e.Situacao, e.Situacao.GetDescription(), e.ATempo,
            e.Sementeira >= cobertura.Inicio && e.Colheita <= cobertura.Fim, e.AnosAbaixo, e.AnosAcima, e.Anos);
        return new(n.MinMm, n.MaxMm, n.CicloDias, TextosAguaCultura.Titulo(principal.Situacao, cultura),
            TextosAguaCultura.Explicar(cultura, n, principal, epocas, cobertura, p.FonteAgua, p.FonteAguaTodoOAno), Resposta(principal), epocas.Select(Resposta).ToList(), origem);
    }

    /// <summary>A lista de locais tem os nomes das estações do INAMET: se a parcela fica longe da estação com esse nome, o local está provavelmente trocado.</summary>
    public static string? AvisoLocal(string? local, IEnumerable<LocalObservacao> estacoes, double lat, double lon, decimal? raioKm)
    {
        if (string.IsNullOrWhiteSpace(local) || raioKm is not { } raio) return null;
        var e = estacoes.FirstOrDefault(x => x.Codigo.Split('-').Contains(local.Trim(), StringComparer.OrdinalIgnoreCase));
        if (e is null) return null;
        var km = DistanciaCalculator.Km(lat, lon, e.Latitude, e.Longitude);
        return (decimal)km <= raio ? null
            : $"Escolheu {local.Trim()}, mas a parcela marcada no mapa fica a {km:0} km da estação de {local.Trim()}. As contas usam o sítio marcado no mapa: confirme se está certo.";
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
                : $"As chuvas costumam começar entre {Dia(e.Inicio)} e {Dia(e.Fim)}." + (e.Longe
                    ? $" Atenção: estas datas vêm da {e.Estacao}, a {e.DistanciaKm:0} km da parcela. Aqui podem ser diferentes."
                    : " É quando a terra costuma ganhar água para semear.")
        ];
    }

    internal static string Dia(DateOnly d) => string.Create(CultureInfo.InvariantCulture, $"{d.Day} de {Nomes[d.Month - 1]}");
}
