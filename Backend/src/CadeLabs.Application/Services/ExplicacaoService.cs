using CadeLabs.Application.Seguranca;
using CadeLabs.Application.Calculators;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Mappers;
using CadeLabs.Application.Models;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;

namespace CadeLabs.Application.Services;

public class ExplicacaoService(
    IApoliceRepository apoliceRepository,
    IParcelaRepository parcelaRepository,
    IFazendaRepository fazendaRepository,
    IProdutoSeguroRepository produtoRepository,
    IEstacaoMeteorologicaRepository estacaoRepository,
    IObservacaoChuvaRepository observacaoRepository,
    IAvaliacaoFaseRepository avaliacaoRepository,
    IIndemnizacaoRepository indemnizacaoRepository,
    IEventoRecebidoRepository eventoRepository,
    IClock clock,
    IAcessoDadosService acesso,
    IPropostaRepository? propostaRepository = null,
    IEventoSinistroRepository? eventoSinistroRepository = null,
    ICotacaoService? cotacaoService = null,
    IParametroActuarialService? parametrosActuariais = null) : IExplicacaoService
{
    public async Task<ExplicacaoCadeiaResponse> ExplicarCotacaoAsync(Guid parcelaId, Guid? produtoId, decimal? capital, DateOnly? dataSementeira,
        CancellationToken ct)
    {
        if (parcelaId == Guid.Empty)
            throw new ValidacaoException(TipoInvalido, "parcelaId", "Indique a parcela (e, opcionalmente, produtoId e capital) ou o id de uma proposta.");
        await acesso.ExigirAsync(RecursoProtegido.Parcela, parcelaId, ct);
        var interna = await (cotacaoService ?? throw new NotSupportedException()).CotarAsync(
            new DTOs.Request.CreateCotacaoRequest(parcelaId, dataSementeira ?? clock.Hoje, capital, ProdutoId: produtoId), ct);
        var usados = interna.Produto is null || parametrosActuariais is null
            ? []
            : await parametrosActuariais.EmVigorAsync(PropostaService.CodigosParaFotografar(interna.Produto), ct);
        return Calculators.ExplicacaoCadeia.Cotacao(interna.Resposta, Parametros.SnapshotRegras.Criar(interna.Produto, usados, clock.AgoraUtc));
    }

    public const string TipoInvalido = "EXPLICACAO_TIPO_INVALIDO";

    public async Task<ExplicacaoCadeiaResponse> ExplicarAsync(string tipo, Guid id, CancellationToken ct)
    {
        switch (tipo?.Trim().ToLowerInvariant())
        {
            case "proposta" or "cotacao" or "simulacao":
            {
                var p = await (propostaRepository ?? throw new NotSupportedException()).GetByIdAsync(id, ct)
                    ?? throw new NotFoundException("Proposta não encontrada.");
                await acesso.ExigirAsync(RecursoProtegido.Parcela, p.ParcelaId, ct);
                var passos = System.Text.Json.JsonSerializer.Deserialize<List<string>>(p.PremioPassosJson) ?? [];
                return Calculators.ExplicacaoCadeia.Proposta(p, Parametros.SnapshotRegras.Ler(p.SnapshotRegrasJson), passos);
            }
            case "apolice":
            {
                await acesso.ExigirAsync(RecursoProtegido.Explicacao, id, ct);
                var a = await apoliceRepository.GetByIdAsync(id, ct) ?? throw new NotFoundException("Apólice não encontrada.");
                var eventos = eventoSinistroRepository is null ? [] : await eventoSinistroRepository.ListAsync(a.Id, null, 500, ct);
                return Calculators.ExplicacaoCadeia.Apolice(a, Parametros.SnapshotRegras.Ler(a.SnapshotRegrasJson), eventos);
            }
            case "evento":
            {
                var e = await (eventoSinistroRepository ?? throw new NotSupportedException()).GetByIdAsync(id, ct)
                    ?? throw new NotFoundException("Evento não encontrado.");
                await acesso.ExigirAsync(RecursoProtegido.Explicacao, e.ApoliceId, ct);
                var a = await apoliceRepository.GetByIdAsync(e.ApoliceId, ct);
                var entradas = System.Text.Json.JsonSerializer.Deserialize<Calculators.EntradasSinistro>(e.EntradasJson,
                    new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web))!;
                return Calculators.ExplicacaoCadeia.Evento(e, entradas, Parametros.SnapshotRegras.Ler(a?.SnapshotRegrasJson));
            }
            default:
                throw new ValidacaoException(TipoInvalido, "tipo", "Use tipo=proposta, apolice ou evento.");
        }
    }

    public async Task<ExplicacaoResponse> GetAsync(Guid apoliceId, CancellationToken ct)
    {
        await acesso.ExigirAsync(RecursoProtegido.Explicacao, apoliceId, ct);
        var apolice = await apoliceRepository.GetByIdAsync(apoliceId, ct)
            ?? throw new NotFoundException("Apólice não encontrada.");
        var parcela = await parcelaRepository.GetByIdAsync(apolice.ParcelaId, ct);
        var fazenda = parcela is null ? null : await fazendaRepository.GetByIdAsync(parcela.FazendaId, ct);
        var produto = apolice.ProdutoId is null ? null : await produtoRepository.GetByIdAsync(apolice.ProdutoId.Value, ct);
        var estacao = apolice.EstacaoId is null ? null : await estacaoRepository.GetByIdAsync(apolice.EstacaoId.Value, ct);
        var indemnizacao = await indemnizacaoRepository.GetByApoliceAsync(apolice.Id, ct);

        PremioResponse? premio = null;
        if (produto is not null && apolice.Estado != EstadoApolice.Recusada)
        {
            var r = PremioCalculator.Calcular(apolice.Capital, produto);
            premio = new PremioResponse(apolice.PremioPuro, apolice.Margem, apolice.Imposto, apolice.PremioTotal, r.Passos);
        }

        // Fases: as gravadas; as que ainda não têm avaliação são calculadas agora (sem gravar).
        var fases = new List<AvaliacaoFaseResponse>();
        var resultados = new List<ResultadoFase>();
        var leituras = new List<ObservacaoChuva>();
        var avaliacoes = new List<AvaliacaoFase>();
        var activaOuEncerrada = apolice.Estado is EstadoApolice.Activa or EstadoApolice.Encerrada;
        if (activaOuEncerrada && produto is not null && estacao is not null && produto.Fases.Count > 0)
        {
            var s = apolice.DataSementeira;
            var ordenadas = produto.Fases.OrderBy(f => f.DiaInicio).ToList();
            leituras = (await observacaoRepository.ListAsync(
                estacao.Id, s.AddDays(ordenadas.Min(f => f.DiaInicio)), s.AddDays(ordenadas.Max(f => f.DiaFim)), ct)).ToList();
            avaliacoes = (await avaliacaoRepository.ListByApoliceAsync(apolice.Id, ct)).ToList();
            var pontos = leituras.Select(l => (l.Data, l.Milimetros)).ToList();

            foreach (var fase in ordenadas)
            {
                var a = avaliacoes.FirstOrDefault(x => x.FaseId == fase.Id);
                var r = a is not null
                    ? AvaliacaoFaseMapper.ToResultado(fase, a, s, apolice.Capital, produto.MinimoCoberturaDadosPercentual, pontos, clock.Hoje, estacao.Nome)
                    : IndemnizacaoCalculator.AvaliarFase(fase, apolice.Capital, s, pontos, clock.Hoje, estacao.Nome, produto.MinimoCoberturaDadosPercentual);
                resultados.Add(r);
                fases.Add(AvaliacaoFaseMapper.ToResponse(fase, r, leituras));
            }
        }

        var alertas = fazenda is null
            ? []
            : await eventoRepository.ListAsync(OrigemDados.Ggpen, TipoEvento.AlertaSeca, fazenda.Localizacao.Provincia, apolice.DataAdesao, ct);

        return new ExplicacaoResponse(
            ApoliceMapper.ToResponse(apolice, clock),
            produto is null ? null : new ProdutoResumoResponse(produto.Id, produto.Nome, produto.TaxaPremio, produto.CapitalPorHectare),
            estacao is null ? null : EstacaoService.ToResponse(estacao),
            premio,
            fases,
            Decisao(apolice, produto, resultados, indemnizacao),
            Fontes(estacao, leituras, alertas, fazenda),
            LinhaTempo(apolice, produto, avaliacoes, leituras, alertas, indemnizacao),
            indemnizacao is null ? null : IndemnizacaoService.ToResponse(indemnizacao));
    }

    private static DecisaoResponse Decisao(Apolice apolice, ProdutoSeguro? produto, List<ResultadoFase> resultados, Indemnizacao? indemnizacao)
    {
        var consolidado = IndemnizacaoCalculator.Consolidar(resultados, apolice.Capital);
        var indemnizacaoResponse = indemnizacao is null ? null : IndemnizacaoService.ToResponse(indemnizacao);

        return apolice.Estado switch
        {
            EstadoApolice.Recusada => new DecisaoResponse("Recusada", "Pedido recusado", null,
                apolice.MotivoRecusa ?? "Pedido recusado.", [], null),
            EstadoApolice.Cotada or EstadoApolice.AguardaPagamento => new DecisaoResponse("PorActivar", "Apólice ainda não activa", null,
                "A cobertura começa depois do pagamento do prémio.", [], null),
            EstadoApolice.Encerrada when indemnizacao is not null && indemnizacao.ValorCalculado > 0 => new DecisaoResponse(
                "ComIndemnizacao", $"Vai receber {indemnizacao.ValorCalculado.ToValor()} AOA", indemnizacao.ValorCalculado,
                $"{indemnizacao.Explicacao} {EstadoPagamento(indemnizacao, produto)}", consolidado.Passos, indemnizacaoResponse),
            EstadoApolice.Encerrada => new DecisaoResponse("SemIndemnizacao", "Sem indemnização", 0m,
                indemnizacao?.Explicacao ?? "Choveu o suficiente em todas as fases.", consolidado.Passos, indemnizacaoResponse),
            _ when resultados.Any(r => r.Estado == EstadoAvaliacaoFase.SuspensaDadosInsuficientes) => new DecisaoResponse(
                "Suspensa", "Decisão suspensa por falta de dados", null,
                $"Faltam leituras de chuva da estação. Sem pelo menos {(produto?.MinimoCoberturaDadosPercentual ?? IndemnizacaoCalculator.CoberturaMinima).ToPercentagem()} dos dias não decidimos (o valor não é zero, fica por decidir).",
                consolidado.Passos, null),
            _ => new DecisaoResponse("EmCurso", "Ainda sem decisão", null,
                $"Estamos a medir a chuva: {resultados.Count(r => r.Estado == EstadoAvaliacaoFase.Fechada)} de {resultados.Count} fases fechadas.",
                consolidado.Passos, null)
        };
    }

    private static string EstadoPagamento(Indemnizacao i, ProdutoSeguro? produto) => i.Estado switch
    {
        EstadoIndemnizacao.Autorizada => i.AutorizadoPor == AuditoriaService.NomeSistema
            ? $"Pagamento autorizado automaticamente (valor até {(produto?.LimiteAutorizacaoAutomatica ?? 0m).ToValor()} AOA)."
            : $"Pagamento autorizado por {i.AutorizadoPor}.",
        EstadoIndemnizacao.AguardaAutorizacao or EstadoIndemnizacao.Calculada =>
            "O valor é alto: aguarda a autorização de um funcionário da NOSSA antes do pagamento.",
        EstadoIndemnizacao.Suspensa => "Pagamento em espera: falta resolver um ponto no processo aberto.",
        EstadoIndemnizacao.PagaSimulada => $"Pago (simulação){(i.PagoEm is null ? "" : $" em {i.PagoEm:dd/MM/yyyy}")}.",
        _ => string.Empty
    };

    private static IReadOnlyList<FonteDadosResponse> Fontes(EstacaoMeteorologica? estacao, List<ObservacaoChuva> leituras,
        IReadOnlyList<EventoRecebido> alertas, Fazenda? fazenda)
    {
        var fontes = new List<FonteDadosResponse>();
        foreach (var grupo in leituras.GroupBy(l => l.Fonte).OrderBy(g => g.Key))
        {
            var simulada = grupo.Key == OrigemDados.Simulada;
            fontes.Add(new FonteDadosResponse(grupo.Key.GetDescription(), "Decide o pagamento", grupo.Count(),
                $"{grupo.Count()} leituras diárias de chuva da estação {estacao?.Nome}" +
                (simulada ? " (simuladas para a demonstração, no lugar do INAMET)." : ".")));
        }
        if (fontes.Count == 0 && estacao is not null)
            fontes.Add(new FonteDadosResponse(estacao.Fonte.GetDescription(), "Decide o pagamento", 0,
                $"Ainda não chegaram leituras da estação {estacao.Nome}."));

        fontes.Add(new FonteDadosResponse(OrigemDados.Ggpen.GetDescription(), "Só aviso", alertas.Count,
            $"{alertas.Count} {(alertas.Count == 1 ? "alerta" : "alertas")} de seca para {fazenda?.Localizacao.Provincia.GetDescription() ?? "a província"}. Não mudam o pagamento."));
        return fontes;
    }

    private static IReadOnlyList<LinhaTempoResponse> LinhaTempo(Apolice apolice, ProdutoSeguro? produto,
        List<AvaliacaoFase> avaliacoes, List<ObservacaoChuva> leituras, IReadOnlyList<EventoRecebido> alertas, Indemnizacao? indemnizacao)
    {
        var itens = new List<LinhaTempoResponse>
        {
            new(apolice.DataAdesao, "Adesao", "Plataforma", $"Pedido de adesão {apolice.Numero}.")
        };

        if (apolice.Estado == EstadoApolice.Recusada)
            itens.Add(new(apolice.DataAdesao, "Recusa", "Plataforma", apolice.MotivoRecusa ?? "Pedido recusado."));
        if (apolice.DataActivacao is not null)
            itens.Add(new(apolice.DataActivacao.Value, "Activacao", "Plataforma",
                $"Prémio pago ({apolice.PremioTotal.ToValor()} AOA). Apólice activa."));

        itens.AddRange(leituras.Select(l => new LinhaTempoResponse(l.RecebidoEm, "Chuva", l.Fonte.GetDescription(),
            $"{l.Data.ToData()}: {l.Milimetros.ToMm()} ({l.Milimetros.ToLitros()} litros por metro quadrado).")));

        itens.AddRange(alertas.Select(a => new LinhaTempoResponse(a.RecebidoEm, "AlertaSeca", a.Fonte.GetDescription(),
            $"{a.Descricao} (só aviso, não paga).")));

        if (produto is not null)
            foreach (var a in avaliacoes.Where(a => a.Estado != EstadoAvaliacaoFase.EmObservacao))
            {
                var fase = produto.Fases.FirstOrDefault(f => f.Id == a.FaseId);
                itens.Add(new(a.UpdatedAt ?? a.CreatedAt, a.Estado == EstadoAvaliacaoFase.Fechada ? "FaseFechada" : "FaseSuspensa",
                    "Motor paramétrico", $"{fase?.Nome}: {a.Explicacao}"));
            }

        if (indemnizacao is not null)
            itens.Add(new(indemnizacao.CalculadaEm, "Decisao", "Motor paramétrico", indemnizacao.Explicacao));

        // A decisão fecha sempre a linha do tempo (é gravada no mesmo pedido que fecha a última fase).
        return itens.OrderBy(i => i.Tipo == "Decisao").ThenBy(i => i.Quando).ToList();
    }

}
