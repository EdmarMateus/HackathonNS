using System.Text.Json;
using CadeLabs.Application.Calculators;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Subscricao;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;
using CadeLabs.Domain.Regras;

namespace CadeLabs.Application.Services;

public interface IIndiceApoliceService
{
    /// <summary>Índice da campanha calculado até hoje (A.5). Provisório enquanto não houver evento determinado; nunca gera pagamento.</summary>
    Task<IndiceApoliceResponse> ObterAsync(Guid apoliceId, CancellationToken ct);
}

public class IndiceApoliceService(IApoliceService apolices, IApoliceRepository repository, IEventoSinistroRepository eventos, ISerieIndiceService series, IClock clock, ISinalGgpnService? sinais = null) : IIndiceApoliceService
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public async Task<IndiceApoliceResponse> ObterAsync(Guid apoliceId, CancellationToken ct)
    {
        _ = await apolices.GetByIdAsync(apoliceId, ct); // 404 se não existir ou for de outro agricultor
        var a = await repository.GetByIdAsync(apoliceId, ct) ?? throw new NotFoundException("Apólice não encontrada.");
        if (CondicoesApolice.Ler(a.CondicoesJson) is not { } c)
            throw new ConflitoException(EventoSinistroService.SemCondicoes, "Esta apólice é anterior ao índice de chuva: não tem período nem normal gravados.");

        var regras = await series.RegrasAsync(ct);
        var tabela = c.Tabela();
        var evento = (await eventos.ListAsync(a.Id, null, 100, ct)).OrderByDescending(e => e.MedidoEm).ThenByDescending(e => e.Nivel).FirstOrDefault();
        // Num cenário de demonstração a série só existe na evidência do evento.
        var demo = evento?.OrigemDados == OrigensDadosEvento.Demonstracao;
        var ev = demo ? JsonSerializer.Deserialize<EvidenciaIndice>(evento!.EvidenciaJson, Json)! : await series.LerAsync(c, a.EstacaoId, clock.Hoje, null, ct);

        decimal acumulado = 0m, confirmacao = 0m;
        var serie = new List<PontoIndiceResponse>();
        foreach (var d in ev.Dias)
        {
            acumulado += d.Mm ?? 0m;
            confirmacao += d.ConfirmacaoMm ?? 0m;
            serie.Add(new(d.Data, d.Mm is { } mm ? Arredondamento.Mm(mm) : null, Arredondamento.Mm(TabelaIndice.Indice(acumulado, c.NormalMm)),
                d.ConfirmacaoMm is not null && ev.NormalConfirmacaoMm is > 0m ? Arredondamento.Mm(confirmacao / ev.NormalConfirmacaoMm.Value * 100m) : null, d.Origem));
        }
        var comDados = ev.Dias.Any(d => d.Mm is not null);
        decimal? indice = comDados ? TabelaIndice.Indice(acumulado, c.NormalMm) : null;
        var fase = SerieIndice.Fase(ev.Dias, c.PeriodoInicio, c.PeriodoFim, regras, clock.Hoje);
        var determinacao = c.PeriodoFim.AddDays(regras.ConsolidacaoDias);
        var fechado = evento is not null && (evento.Tipo != TipoEventoIndice.Excesso || fase == FaseIndice.Final);
        // A seca só se diz no fim; antes disso, um índice baixo só quer dizer que a campanha ainda vai a meio.
        var nivel = indice is { } i && tabela.Avaliar(i) is { } n && (n.Tipo == TipoEventoIndice.Excesso || clock.Hoje > c.PeriodoFim) ? n : null;
        var oque = nivel is null ? "sem evento" : nivel.Nome.ToLowerInvariant();
        var frase = fase == FaseIndice.PorIniciar ? $"A cobertura começa a {c.PeriodoInicio.ToData()}."
            : indice is null ? "Ainda não chegaram dados de chuva desta campanha."
            : fechado ? $"Resultado final: {indice:0}% da normal, {oque}"
            : $"Estado provisório: {indice:0}% da normal, {oque}";
        return new(a.Id, c.Campanha, c.PeriodoInicio, c.PeriodoFim, fase, fase.GetDescription(), !fechado, frase, indice is { } x ? Arredondamento.Mm(x) : null, nivel?.Nome,
            Arredondamento.Mm(c.NormalMm), c.Limites, serie, ev.Fonte, ev.FonteConfirmacao, serie.LastOrDefault()?.ConfirmacaoPct, SerieIndice.Qualidade(ev.Dias, regras), determinacao, demo, ev.Nota)
        {
            // Depois do evento vale o sinal que ficou gravado com ele; antes, o do estado provisório.
            SinalGgpn = evento is not null ? LimiteEvento.Entradas(evento)?.Verificacoes?.Sinal
                : sinais is null ? null : nivel is null && clock.Hoje <= c.PeriodoFim || indice is null ? sinais.PorDeterminar(c) : await sinais.AvaliarAsync(c, clock.Hoje < c.PeriodoFim ? clock.Hoje : c.PeriodoFim, nivel?.Tipo, ct)
        };
    }
}
