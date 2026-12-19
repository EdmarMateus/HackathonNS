using CadeLabs.Application.Calculators;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Subscricao;
using CadeLabs.Domain.Catalogos;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;

namespace CadeLabs.Application.Services;

public interface IClimaApoliceService
{
    /// <summary>A10: série diária da fonte Principal da zona e da apólice nos últimos <paramref name="dias"/> dias (até ontem).</summary>
    Task<ClimaApoliceResponse> ClimaAsync(Guid apoliceId, int dias, CancellationToken ct);
    /// <summary>Fonte Principal da província (estação terrestre, nunca grelha nem CHIRPS); null se não houver.</summary>
    Task<FonteClimaResponse?> FontePrincipalDaProvinciaAsync(Provincia provincia, CancellationToken ct);
}

/// <summary>
/// Clima de uma apólice (A10). A fonte é sempre a Principal atribuída à província do local da apólice, preferindo uma estação (INAMET
/// quando houver); uma grelha de satélite (CHIRPS) nunca é a decisora mostrada. Dias sem valor válido ficam com mm nulo (em falta não é
/// zero). O limite é o do último evento da apólice; sem evento, o da seca ligeira da apólice.
/// </summary>
public class ClimaApoliceService(
    IApoliceService apolices,
    IApoliceRepository apoliceRepository,
    IFonteChuvaService fonteChuva,
    IParcelaRepository parcelas,
    IFazendaRepository fazendas,
    IAtribuicaoFonteRepository atribuicoes,
    IFonteDadosRepository fontes,
    IObservacaoPrecipitacaoRepository observacoes,
    IEventoSinistroRepository eventos,
    IClock clock) : IClimaApoliceService
{
    public const string SemFontePrincipal = "SEM_FONTE_PRINCIPAL";
    public const string DadosEmFalta = "DADOS_EM_FALTA";
    public const string SemLocal = "SEM_LOCAL_DE_OBSERVACAO";

    public async Task<ClimaApoliceResponse> ClimaAsync(Guid apoliceId, int dias, CancellationToken ct)
    {
        if (dias is < 1 or > 366) throw new ValidacaoException("DIAS_INVALIDOS", "dias", "Indique entre 1 e 366 dias.");
        _ = await apolices.GetByIdAsync(apoliceId, ct); // 404 se não existir ou for de outro agricultor
        var apolice = await apoliceRepository.GetByIdAsync(apoliceId, ct) ?? throw new NotFoundException("Apólice não encontrada.");
        var fim = clock.Hoje.AddDays(-1);
        var inicio = fim.AddDays(-(dias - 1));
        var diasJanela = Enumerable.Range(0, dias).Select(i => inicio.AddDays(i)).ToList();
        var limite = await LimiteAsync(apolice, ct);

        var local = apolice.EstacaoId is { } est ? await fonteChuva.LocalDeObservacaoAsync(est, ct) : null;
        var provincia = local?.Provincia ?? await ProvinciaAsync(apolice, ct);
        var nomeEstacao = local is { Tipo: TipoLocalObservacao.Estacao } ? CondicoesApolice.Ler(apolice.CondicoesJson)?.Referencia.Nome ?? local.Codigo : null;
        var fonte = provincia is { } prov ? await FontePrincipalAsync(prov, ct) : null;
        var vazia = diasJanela.Select(d => new SerieDiariaPontoResponse(d, null)).ToList();
        if (fonte is null)
            return new ClimaApoliceResponse(apolice.Id, vazia, limite, null, 0, dias, null, null,
                $"{SemFontePrincipal}: não há leituras diárias de estação activas nesta província. O índice da campanha usa a referência escrita na apólice.")
                { EstacaoNome = nomeEstacao, EstacaoVirtual = local?.Virtual ?? false };
        var fonteResp = new FonteClimaResponse(fonte.Codigo, fonte.Nome, PapelFonte.Principal.GetDescription(), fonte.ResolucaoTemporal.GetDescription());
        if (local is null)
            return new ClimaApoliceResponse(apolice.Id, vazia, limite, null, 0, dias, fonteResp, null,
                $"{SemLocal}: a apólice não tem estação ligada.");

        var obs = (await observacoes.ListAsync([fonte.Id], [local.Id], inicio, fim, ct))
            .Where(o => o.Granularidade == Granularidade.Diaria && o.Inicio >= inicio && o.Inicio <= fim)
            .GroupBy(o => o.Inicio).ToDictionary(g => g.Key, g => g.OrderByDescending(o => o.IngeridaEm).First());
        var serie = diasJanela.Select(d => new SerieDiariaPontoResponse(d,
            obs.TryGetValue(d, out var o) && o.Milimetros is not null && o.EstadoQualidade == EstadoQualidadeObservacao.Valida
                ? Arredondamento.Mm(o.MilimetrosCalibrados ?? o.Milimetros.Value) : null)).ToList();
        var comDados = serie.Count(p => p.Mm is not null);
        var ultima = obs.Count == 0 ? (DateTime?)null : obs.Values.Max(o => o.IngeridaEm);
        return new ClimaApoliceResponse(apolice.Id, serie, limite, comDados == 0 ? null : serie.Sum(p => p.Mm ?? 0m), comDados, dias, fonteResp, ultima,
            comDados < dias ? $"{DadosEmFalta}: {dias - comDados} de {dias} dias sem valor válido da fonte principal (em falta não é zero)." : null)
            { EstacaoNome = nomeEstacao, EstacaoVirtual = local.Virtual };
    }

    public async Task<FonteClimaResponse?> FontePrincipalDaProvinciaAsync(Provincia provincia, CancellationToken ct) =>
        await FontePrincipalAsync(provincia, ct) is { } f
            ? new FonteClimaResponse(f.Codigo, f.Nome, PapelFonte.Principal.GetDescription(), f.ResolucaoTemporal.GetDescription())
            : null;

    private async Task<Provincia?> ProvinciaAsync(Apolice a, CancellationToken ct)
    {
        var parcela = await parcelas.GetByIdAsync(a.ParcelaId, ct);
        return parcela is null ? null : (await fazendas.GetByIdAsync(parcela.FazendaId, ct))?.Localizacao.Provincia;
    }

    /// <summary>Principal da província por prioridade, só fontes activas e nunca grelha de satélite; INAMET primeiro em empate.</summary>
    private async Task<FonteDados?> FontePrincipalAsync(Provincia provincia, CancellationToken ct)
    {
        var todas = (await fontes.ListAsync(ct)).ToDictionary(f => f.Id);
        return (await atribuicoes.ListAsync(ct))
            .Where(a => a.Provincia == provincia && a.Papel == PapelFonte.Principal && todas.ContainsKey(a.FonteDadosId))
            .Select(a => (a.Prioridade, Fonte: todas[a.FonteDadosId]))
            .Where(x => x.Fonte.Activa && x.Fonte.Tipo != TipoFonteDados.Grelha
                        && !x.Fonte.Codigo.StartsWith(CatalogoFontes.Chirps, StringComparison.OrdinalIgnoreCase))
            .OrderBy(x => x.Prioridade).ThenBy(x => x.Fonte.Codigo.StartsWith(CatalogoFontes.Inamet, StringComparison.OrdinalIgnoreCase) ? 0 : 1)
            .Select(x => x.Fonte).FirstOrDefault();
    }

    private async Task<LimiteClimaResponse?> LimiteAsync(Apolice a, CancellationToken ct)
    {
        if ((await eventos.ListAsync(a.Id, null, 1, ct)).FirstOrDefault() is { } e)
        {
            var l = LimiteEvento.Calcular(e);
            return new LimiteClimaResponse(l.LimiteMm, "mm", l.Direccao, e.JanelaFim.DayNumber - e.JanelaInicio.DayNumber + 1);
        }
        if (CondicoesApolice.Ler(a.CondicoesJson) is not { } c) return null;
        var l1 = LimiteEvento.Calcular(c.Tabela().Niveis, 0.99m * c.NormalMm, c.NormalMm); // sem evento: o primeiro limite de seca
        return new LimiteClimaResponse(l1.LimiteMm, "mm", l1.Direccao, c.PeriodoFim.DayNumber - c.PeriodoInicio.DayNumber + 1);
    }
}
