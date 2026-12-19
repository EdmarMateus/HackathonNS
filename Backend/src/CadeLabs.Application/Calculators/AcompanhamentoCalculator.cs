using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Subscricao;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Regras;

namespace CadeLabs.Application.Calculators;

/// <summary>Como vai a chuva do período de uma apólice, face aos limites. Só informa: quem decide é o evento (SinistroCalculator).</summary>
public static class AcompanhamentoCalculator
{
    /// <summary>Nulo nas apólices anteriores ao Anexo A (sem condições gravadas).</summary>
    public static AcompanhamentoResponse? Calcular(Apolice a, IEnumerable<ObservacaoChuva> leituras, DateOnly hoje)
    {
        if (CondicoesApolice.Ler(a.CondicoesJson) is not { } c) return null;
        var porDia = leituras.Where(l => l.Data >= c.PeriodoInicio && l.Data <= c.PeriodoFim).GroupBy(l => l.Data).ToDictionary(g => g.Key, g => g.First().Milimetros);
        var dias = c.PeriodoFim.DayNumber - c.PeriodoInicio.DayNumber + 1;
        var acumulado = 0m;
        var serie = new List<PontoSerieResponse>();
        for (var d = c.PeriodoInicio; d <= c.PeriodoFim && d <= hoje; d = d.AddDays(1))
        {
            decimal? mm = porDia.TryGetValue(d, out var v) ? v : null;
            serie.Add(new(d, mm, acumulado += mm ?? 0m));
        }
        var indice = TabelaIndice.Indice(acumulado, c.NormalMm);
        var fechado = hoje > c.PeriodoFim;
        // A seca só se conhece no fim do período; o excesso já conta antes.
        var nivel = porDia.Count == 0 ? null : c.Tabela().Avaliar(indice) is { } n && (fechado || n.Tipo == TipoEventoIndice.Excesso) ? n : null;
        var estado = hoje < c.PeriodoInicio ? "PorIniciar" : fechado ? "Terminado" : "EmCurso";
        var mensagem = estado switch
        {
            "PorIniciar" => $"A cobertura começa a {c.PeriodoInicio.ToData()}.",
            _ when porDia.Count == 0 => "Ainda não chegaram leituras de chuva deste período.",
            _ => $"Choveu {acumulado.ToMm()} desde {c.PeriodoInicio.ToData()} ({indice:0} % da normal do período, {c.NormalMm.ToMm()}), com leituras de {porDia.Count} de {dias} dias." +
                 (nivel is null ? "" : $" Já está no nível {nivel.Nome.ToLowerInvariant()}.")
        };
        return new AcompanhamentoResponse(c.PeriodoInicio, c.PeriodoFim, estado, dias, porDia.Count, Arredondamento.Mm(acumulado), Arredondamento.Mm(c.NormalMm),
            Arredondamento.Mm(indice), nivel?.Nome, c.Limites, mensagem, serie);
    }
}
