using CadeLabs.Application.Seguranca;
using CadeLabs.Application.Calculators;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Mappers;
using CadeLabs.Application.Subscricao;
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
    IIndemnizacaoRepository indemnizacaoRepository,
    IEventoRecebidoRepository eventoRepository,
    IClock clock,
    IAcessoDadosService acesso,
    IPropostaRepository? propostaRepository = null,
    IEventoSinistroRepository? eventoSinistroRepository = null,
    ICotacaoService? cotacaoService = null) : IExplicacaoService
{
    public async Task<ExplicacaoCadeiaResponse> ExplicarCotacaoAsync(Guid parcelaId, Guid? produtoId, decimal? capital,
        CancellationToken ct)
    {
        if (parcelaId == Guid.Empty)
            throw new ValidacaoException(TipoInvalido, "parcelaId", "Indique a parcela (e, opcionalmente, produtoId e capital) ou o id de uma proposta.");
        await acesso.ExigirAsync(RecursoProtegido.Parcela, parcelaId, ct);
        var interna = await (cotacaoService ?? throw new NotSupportedException()).CotarAsync(
            new DTOs.Request.CreateCotacaoRequest(parcelaId, capital, ProdutoId: produtoId), ct);
        return Calculators.ExplicacaoCadeia.Cotacao(interna.Resposta, Parametros.SnapshotRegras.Criar(interna.Produto, interna.Parametros, clock.AgoraUtc));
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

        var condicoes = CondicoesApolice.Ler(apolice.CondicoesJson);
        var premio = apolice.Estado == EstadoApolice.Recusada ? null
            : new PremioResponse(apolice.PremioPuro, apolice.Margem, apolice.Imposto, apolice.PremioTotal, condicoes?.Premio.Passos ?? []);
        var leituras = estacao is null || condicoes is null ? []
            : (await observacaoRepository.ListAsync(estacao.Id, condicoes.PeriodoInicio, condicoes.PeriodoFim, ct)).ToList();
        var acompanhamento = apolice.Estado is EstadoApolice.Activa or EstadoApolice.Encerrada ? AcompanhamentoCalculator.Calcular(apolice, leituras, clock.Hoje) : null;
        var evento = eventoSinistroRepository is null ? null : (await eventoSinistroRepository.ListAsync(apolice.Id, null, 1, ct)).FirstOrDefault();

        var alertas = fazenda is null
            ? []
            : await eventoRepository.ListAsync(OrigemDados.Ggpen, TipoEvento.AlertaSeca, fazenda.Localizacao.Provincia, apolice.DataAdesao, ct);

        return new ExplicacaoResponse(
            ApoliceMapper.ToResponse(apolice, clock),
            produto is null ? null : new ProdutoResumoResponse(produto.Id, produto.Nome, produto.Versao),
            estacao is null ? null : EstacaoService.ToResponse(estacao),
            premio,
            acompanhamento,
            Decisao(apolice, produto, acompanhamento, evento, indemnizacao),
            Fontes(estacao, leituras, alertas, fazenda),
            LinhaTempo(apolice, leituras, alertas, evento, indemnizacao),
            indemnizacao is null ? null : IndemnizacaoService.ToResponse(indemnizacao));
    }

    private static DecisaoResponse Decisao(Apolice apolice, ProdutoSeguro? produto, AcompanhamentoResponse? acompanhamento, EventoSinistro? evento, Indemnizacao? indemnizacao)
    {
        if (apolice.Estado == EstadoApolice.Recusada)
            return new("Recusada", "Pedido recusado", null, apolice.MotivoRecusa ?? "Pedido recusado.", [], null);
        if (apolice.Estado == EstadoApolice.Arquivada)
            return new("Arquivada", "Arquivada (modelo anterior)", null, "Esta apólice é de um modelo ou de uma cultura que já não existe. Fica só para consulta.", [], null);
        if (apolice.Estado is EstadoApolice.Cotada or EstadoApolice.AguardaPagamento)
            return new("PorActivar", "Apólice ainda não activa", null, "A cobertura começa depois do pagamento do prémio.", [], null);
        if (evento is not null)
        {
            var passos = System.Text.Json.JsonSerializer.Deserialize<List<string>>(evento.PassosJson) ?? [];
            var motivos = string.Join(" ", System.Text.Json.JsonSerializer.Deserialize<List<string>>(evento.MotivosJson) ?? []);
            return evento.Estado switch
            {
                EstadoEventoSinistro.Aprovado or EstadoEventoSinistro.Pago => new("ComIndemnizacao",
                    $"{(evento.Estado == EstadoEventoSinistro.Pago ? "Recebeu" : "Vai receber")} {evento.ValorCalculado.ToValor()} AOA", evento.ValorCalculado,
                    LimiteEvento.Calcular(evento).Regra, passos, null),
                EstadoEventoSinistro.Rejeitado => new("SemIndemnizacao", "Sem indemnização", 0m, motivos, passos, null),
                EstadoEventoSinistro.Suspenso => new("Suspensa", "Decisão suspensa por falta de dados", null, motivos, passos, null),
                _ => new("EmCurso", "Em análise", null, motivos, passos, null)
            };
        }
        if (indemnizacao is not null) // apólices anteriores ao Anexo A
            return new(indemnizacao.ValorCalculado > 0 ? "ComIndemnizacao" : "SemIndemnizacao",
                indemnizacao.ValorCalculado > 0 ? $"Vai receber {indemnizacao.ValorCalculado.ToValor()} AOA" : "Sem indemnização", indemnizacao.ValorCalculado,
                $"{indemnizacao.Explicacao} {EstadoPagamento(indemnizacao, produto)}".TrimEnd(), [], IndemnizacaoService.ToResponse(indemnizacao));
        return new("EmCurso", "Ainda sem decisão", null, acompanhamento?.Mensagem ?? "Ainda sem decisão.", [], null);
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

    private static IReadOnlyList<LinhaTempoResponse> LinhaTempo(Apolice apolice, List<ObservacaoChuva> leituras,
        IReadOnlyList<EventoRecebido> alertas, EventoSinistro? evento, Indemnizacao? indemnizacao)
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

        if (evento is not null)
            itens.Add(new(evento.CreatedAt, "Decisao", "Motor paramétrico", $"Evento {evento.Referencia}: {evento.Estado.GetDescription().ToLowerInvariant()}. {LimiteEvento.Calcular(evento).Regra}"));
        if (indemnizacao is not null)
            itens.Add(new(indemnizacao.CalculadaEm, "Decisao", "Motor paramétrico", indemnizacao.Explicacao));

        // A decisão fecha sempre a linha do tempo .
        return itens.OrderBy(i => i.Tipo == "Decisao").ThenBy(i => i.Quando).ToList();
    }

}
