using CadeLabs.Application.Calculators;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Interfaces;
using CadeLabs.Domain.Catalogos;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;

namespace CadeLabs.Application.Services;

public record LeituraFonteSimuladaRequest(string FonteCodigo, decimal ChuvaMm, int? DiasComDados = null);

public record SimularGatilhoMultiFonteRequest(
    Guid? FaseId = null,
    decimal? GatilhoExcessoMm = null,
    decimal? SaidaExcessoMm = null,
    IReadOnlyList<LeituraFonteSimuladaRequest>? Leituras = null,
    bool PersistirEvento = false);

public record FaseGatilhoMultiFonteResponse(
    Guid FaseId,
    string FaseNome,
    DateOnly DataInicio,
    DateOnly DataFim,
    decimal CapitalFase,
    decimal GatilhoSecaMm,
    decimal SaidaSecaMm,
    decimal GatilhoExcessoMm,
    decimal SaidaExcessoMm,
    ResultadoGatilhoMultiFonte Resultado);

public record AvaliacaoMultiFonteApoliceResponse(
    Guid ApoliceId,
    string ApoliceNumero,
    string ProdutoNome,
    decimal CapitalTotal,
    int MinimoFontesExigido,
    bool AlgumGatilhoDisparado,
    decimal IndemnizacaoTotalEstimada,
    IReadOnlyList<string> FontesConfiguradas,
    IReadOnlyList<FaseGatilhoMultiFonteResponse> Fases,
    Guid? EventoSinistroId = null,
    string? Mensagem = null);

public interface IGatilhoMultiFonteService
{
    Task<AvaliacaoMultiFonteApoliceResponse> AvaliarAsync(Guid apoliceId, CancellationToken ct);
    Task<AvaliacaoMultiFonteApoliceResponse> SimularAsync(Guid apoliceId, SimularGatilhoMultiFonteRequest request, CancellationToken ct);
}

public class GatilhoMultiFonteService(
    IApoliceRepository apolices,
    IProdutoSeguroRepository produtos,
    IFonteDadosRepository fontesRepo,
    IFonteChuvaService fonteChuva,
    IObservacaoPrecipitacaoRepository observacoes,
    IEventoSinistroService? eventos = null) : IGatilhoMultiFonteService
{
    public Task<AvaliacaoMultiFonteApoliceResponse> AvaliarAsync(Guid apoliceId, CancellationToken ct) =>
        SimularAsync(apoliceId, new SimularGatilhoMultiFonteRequest(), ct);

    public async Task<AvaliacaoMultiFonteApoliceResponse> SimularAsync(Guid apoliceId, SimularGatilhoMultiFonteRequest request, CancellationToken ct)
    {
        var apolice = await apolices.GetByIdAsync(apoliceId, ct) ?? throw new NotFoundException("Apólice não encontrada.");
        if (apolice.ProdutoId is null)
            throw new DomainException("A apólice não tem produto associado.");

        var produto = await produtos.GetByIdAsync(apolice.ProdutoId.Value, ct)
            ?? throw new NotFoundException("Produto não encontrado.");

        var todasFontes = (await fontesRepo.ListAsync(ct))
            .Where(f => f.Activa && f.Codigo != CatalogoFontes.Simulada)
            .OrderBy(f => f.Codigo)
            .ToList();
        var nomePorCodigo = todasFontes.ToDictionary(f => f.Codigo, f => f.Nome, StringComparer.OrdinalIgnoreCase);
        var codigosConfigurados = todasFontes.Select(f => f.Codigo).ToList();

        LocalObservacao? local = apolice.EstacaoId is { } estId
            ? await fonteChuva.LocalDeObservacaoAsync(estId, ct)
            : null;

        var fases = produto.Fases.OrderBy(f => f.DiaInicio).ToList();
        if (request.FaseId is { } faseId)
            fases = fases.Where(f => f.Id == faseId).ToList();
        if (fases.Count == 0)
            throw new NotFoundException("Fase não encontrada para esta apólice.");

        var inicioGeral = apolice.DataSementeira.AddDays(fases.Min(f => f.DiaInicio));
        var fimGeral = apolice.DataSementeira.AddDays(fases.Max(f => f.DiaFim));

        IReadOnlyList<ObservacaoPrecipitacao> obsReais = [];
        if (local is not null && todasFontes.Count > 0 && request.Leituras is null)
        {
            var fonteIds = todasFontes.Select(f => f.Id).ToList();
            obsReais = await observacoes.ListAsync(fonteIds, [local.Id], inicioGeral, fimGeral, ct);
        }

        var idPorCodigo = todasFontes.ToDictionary(f => f.Id, f => f.Codigo);
        var respostasFases = new List<FaseGatilhoMultiFonteResponse>(fases.Count);

        foreach (var fase in fases)
        {
            var inicio = apolice.DataSementeira.AddDays(fase.DiaInicio);
            var fim = apolice.DataSementeira.AddDays(fase.DiaFim);
            var diasJanela = fase.DiaFim - fase.DiaInicio + 1;
            var capitalFase = Arredondamento.Aoa(apolice.Capital * fase.PesoCapital);

            var gatilhoSeca = fase.Indice == TipoIndice.ExcessoMm ? 0m : fase.GatilhoMm;
            var saidaSeca = fase.Indice == TipoIndice.ExcessoMm ? 0m : fase.SaidaMm;
            var gatilhoExcesso = request.GatilhoExcessoMm
                ?? (fase.Indice == TipoIndice.ExcessoMm ? fase.GatilhoMm : Math.Max(180m, fase.GatilhoMm * 2.5m));
            var saidaExcesso = request.SaidaExcessoMm
                ?? (fase.Indice == TipoIndice.ExcessoMm ? fase.SaidaMm : Math.Max(300m, gatilhoExcesso * 1.6m));

            IReadOnlyList<LeituraFonteJanela> leiturasJanela;
            if (request.Leituras is { Count: > 0 } simuladas)
            {
                leiturasJanela = simuladas.Select(s => new LeituraFonteJanela(
                    s.FonteCodigo.Trim().ToUpperInvariant(),
                    nomePorCodigo.GetValueOrDefault(s.FonteCodigo.Trim(), s.FonteCodigo.Trim()),
                    s.ChuvaMm,
                    s.DiasComDados ?? diasJanela)).ToList();
            }
            else
            {
                leiturasJanela = obsReais
                    .Where(o => o.Inicio >= inicio && o.Fim <= fim && o.Milimetros is not null && idPorCodigo.ContainsKey(o.FonteDadosId))
                    .GroupBy(o => idPorCodigo[o.FonteDadosId])
                    .Select(g => new LeituraFonteJanela(
                        g.Key,
                        nomePorCodigo.GetValueOrDefault(g.Key, g.Key),
                        g.Sum(x => x.MilimetrosCalibrados ?? x.Milimetros ?? 0m),
                        g.Sum(x => Math.Max(1, x.Fim.DayNumber - x.Inicio.DayNumber + 1))))
                    .OrderBy(x => x.FonteCodigo)
                    .ToList();
            }

            var resultado = GatilhoMultiFonteCalculator.Avaliar(
                capitalFase,
                gatilhoSeca,
                saidaSeca,
                gatilhoExcesso,
                saidaExcesso,
                diasJanela,
                produto.MinimoCoberturaDadosPercentual,
                leiturasJanela);

            respostasFases.Add(new FaseGatilhoMultiFonteResponse(
                fase.Id,
                fase.Nome,
                inicio,
                fim,
                capitalFase,
                gatilhoSeca,
                saidaSeca,
                gatilhoExcesso,
                saidaExcesso,
                resultado));
        }

        var disparada = respostasFases.FirstOrDefault(f => f.Resultado.GatilhoDisparado);
        var totalEstimado = Math.Min(apolice.Capital, respostasFases.Sum(f => f.Resultado.ValorIndemnizacaoEstimado));
        Guid? eventoId = null;
        string? mensagem = null;

        if (request.PersistirEvento && disparada is not null && eventos is not null)
        {
            var r = disparada.Resultado;
            var fontesQueDispararam = r.Fontes.Where(f => f.DisparouSeca || f.DisparouExcesso).ToList();
            var mediaChuva = fontesQueDispararam.Average(f => f.ChuvaMm);
            var normalEstimada = disparada.Resultado.TipoEvento == "ExcessoChuva"
                ? disparada.GatilhoExcessoMm / 1.5m
                : Math.Max(1m, disparada.GatilhoSecaMm / 0.8m);
            var ev = await eventos.GerarAsync(new DTOs.Request.GerarEventoRequest(
                apolice.Id,
                disparada.DataInicio,
                disparada.DataFim,
                Arredondamento.Mm(mediaChuva),
                Arredondamento.Mm(normalEstimada),
                Fonte: string.Join("+", fontesQueDispararam.Select(f => f.FonteCodigo)),
                Consenso: EstadoConsensoJanela.Concordante), ct);
            eventoId = ev.Id;
            mensagem = $"Evento {ev.Id} gerado ({ev.Estado}) com confirmação de {fontesQueDispararam.Count} fontes ({string.Join(", ", fontesQueDispararam.Select(f => f.FonteCodigo))}).";
        }

        return new AvaliacaoMultiFonteApoliceResponse(
            apolice.Id,
            apolice.Numero,
            produto.Nome,
            apolice.Capital,
            GatilhoMultiFonteCalculator.MinimoFontesPadrao,
            disparada is not null,
            Arredondamento.Aoa(totalEstimado),
            codigosConfigurados,
            respostasFases,
            eventoId,
            mensagem);
    }
}
