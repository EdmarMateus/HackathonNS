using CadeLabs.Application.Auditoria;
using CadeLabs.Application.Calculators;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Mappers;
using CadeLabs.Application.Models;
using CadeLabs.Application.Notificacoes;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;
using CadeLabs.Domain.Regras;

namespace CadeLabs.Application.Services;

public class MotorParametricoService(
    IProdutoSeguroRepository produtoRepository,
    IEstacaoMeteorologicaRepository estacaoRepository,
    IObservacaoChuvaRepository observacaoRepository,
    IAvaliacaoFaseRepository avaliacaoRepository,
    IIndemnizacaoRepository indemnizacaoRepository,
    INotificacaoService notificacaoService,
    ICasoRegisto casoRegisto,
    IAuditoriaService auditoria,
    IClock clock,
    IUnitOfWork unitOfWork) : IMotorParametricoService
{
    public async Task<IReadOnlyList<AvaliacaoFaseResponse>> AvaliarApoliceAsync(Apolice apolice, CancellationToken ct)
    {
        if (apolice.ProdutoId is null || apolice.EstacaoId is null)
            throw new DomainException("A apólice não tem produto ou estação associados.");

        var produto = await produtoRepository.GetByIdAsync(apolice.ProdutoId.Value, ct)
            ?? throw new NotFoundException("Produto não encontrado.");
        var estacao = await estacaoRepository.GetByIdAsync(apolice.EstacaoId.Value, ct)
            ?? throw new NotFoundException("Estação não encontrada.");

        var fases = produto.Fases.OrderBy(f => f.DiaInicio).ToList();
        var s = apolice.DataSementeira;
        var leituras = await observacaoRepository.ListAsync(
            estacao.Id, s.AddDays(fases.Min(f => f.DiaInicio)), s.AddDays(fases.Max(f => f.DiaFim)), ct);
        var pontos = leituras.Select(l => (l.Data, l.Milimetros)).ToList();
        var avaliacoes = (await avaliacaoRepository.ListByApoliceAsync(apolice.Id, ct)).ToList();

        var resultados = new List<ResultadoFase>();
        var respostas = new List<AvaliacaoFaseResponse>();

        foreach (var fase in fases)
        {
            var avaliacao = avaliacoes.FirstOrDefault(a => a.FaseId == fase.Id);
            var estadoAnterior = avaliacao?.Estado;
            ResultadoFase r;

            if (avaliacao?.Estado == EstadoAvaliacaoFase.Fechada)
            {
                r = AvaliacaoFaseMapper.ToResultado(fase, avaliacao, s, apolice.Capital, produto.MinimoCoberturaDadosPercentual, pontos, clock.Hoje, estacao.Nome); // fase fechada não muda
            }
            else
            {
                r = IndemnizacaoCalculator.AvaliarFase(fase, apolice.Capital, s, pontos, clock.Hoje, estacao.Nome, produto.MinimoCoberturaDadosPercentual);

                if (avaliacao is null)
                {
                    avaliacao = new AvaliacaoFase { ApoliceId = apolice.Id, FaseId = fase.Id };
                    await avaliacaoRepository.AddAsync(avaliacao, ct);
                    avaliacoes.Add(avaliacao);
                }

                avaliacao.AcumuladoMm = r.AcumuladoMm;
                avaliacao.DiasComDados = r.DiasComDados;
                avaliacao.DiasJanela = r.DiasJanela;
                avaliacao.Estado = r.Estado;
                avaliacao.Severidade = r.Severidade ?? 0m;
                avaliacao.ValorCalculado = r.ValorCalculado ?? 0m; // coluna NOT NULL; a API mostra null se não estiver Fechada
                avaliacao.Explicacao = r.Explicacao;
                avaliacao.PassosJson = AvaliacaoFaseMapper.SerializarPassos(r.Passos);

                if (r.Estado == EstadoAvaliacaoFase.Fechada)
                    await notificacaoService.NotificarAsync(apolice,
                        r.ValorCalculado > 0 ? TipoNotificacao.Indemnizacao : TipoNotificacao.SemIndemnizacao,
                        $"{fase.Nome} terminou", r.MensagemSimples, ct);
                else if (r.Estado == EstadoAvaliacaoFase.SuspensaDadosInsuficientes)
                    await notificacaoService.NotificarAsync(apolice, TipoNotificacao.AlertaChuva,
                        $"{fase.Nome}: faltam dados", r.MensagemSimples, ct);

                // Suspensa por falta de dados → processo para um funcionário acompanhar.
                if (r.Estado == EstadoAvaliacaoFase.SuspensaDadosInsuficientes && estadoAnterior != EstadoAvaliacaoFase.SuspensaDadosInsuficientes)
                    await casoRegisto.AbrirAutomaticoAsync(apolice, TipoCaso.DadosInsuficientes, PrioridadeCaso.Normal,
                        $"Dados de chuva insuficientes · {fase.Nome}",
                        $"{r.Explicacao} A decisão desta fase fica suspensa (não é zero) até haver dados suficientes da {IndemnizacaoCalculator.LocalFonte(estacao.Nome)}.", ct);
                // Os dados chegaram e a fase fechou → anotar o processo aberto.
                else if (r.Estado == EstadoAvaliacaoFase.Fechada && estadoAnterior == EstadoAvaliacaoFase.SuspensaDadosInsuficientes)
                    await casoRegisto.AnotarCasosDaApoliceAsync(apolice.Id, TipoCaso.DadosInsuficientes,
                        $"Chegaram mais leituras: {fase.Nome} fechada com {r.DiasComDados} de {r.DiasJanela} dias. {r.Explicacao}", true,
                        EstadoCaso.EmAnalise, ct);
            }

            resultados.Add(r);
            respostas.Add(AvaliacaoFaseMapper.ToResponse(fase, r, leituras));
        }

        var decisao = IndemnizacaoCalculator.Consolidar(resultados, apolice.Capital);
        if (apolice.Estado == EstadoApolice.Activa && decisao.Decidida)
            await EncerrarAsync(apolice, produto, fases, resultados, decisao, ct);

        await unitOfWork.SaveChangesAsync(ct);
        return respostas;
    }

    private async Task EncerrarAsync(Apolice apolice, ProdutoSeguro produto, List<FaseCobertura> fases, List<ResultadoFase> resultados,
        ResultadoIndemnizacao decisao, CancellationToken ct)
    {
        apolice.Estado = EstadoApolice.Encerrada;

        var linhas = string.Join(" ", fases.Zip(resultados, MensagensNotificacao.LinhaFase));
        var explicacao = decisao.Total > 0
            ? $"{linhas} Total a receber: {decisao.Total.ToValor()} AOA."
            : $"Choveu o suficiente em todas as fases. {linhas} O seguro só paga quando a chuva fica abaixo do gatilho, por isso não há indemnização.";

        var indemnizacao = await indemnizacaoRepository.GetByApoliceAsync(apolice.Id, ct);
        if (indemnizacao is null)
        {
            indemnizacao = new Indemnizacao { ApoliceId = apolice.Id };
            await indemnizacaoRepository.AddAsync(indemnizacao, ct);
        }

        var estado = RegrasIndemnizacao.EstadoInicial(decisao.Total, produto.LimiteAutorizacaoAutomatica);
        indemnizacao.ValorCalculado = decisao.Total;
        indemnizacao.Estado = estado;
        indemnizacao.Explicacao = explicacao;
        indemnizacao.CalculadaEm = clock.AgoraUtc;
        if (estado == EstadoIndemnizacao.Autorizada)
        {
            indemnizacao.AutorizadoPor = AuditoriaService.NomeSistema;
            indemnizacao.AutorizadoEm = clock.AgoraUtc;
        }

        var (titulo, mensagem) = estado switch
        {
            EstadoIndemnizacao.SemDireito => ("Este ano não há indemnização", explicacao),
            EstadoIndemnizacao.AguardaAutorizacao => ($"Calculámos {decisao.Total.ToValor()} AOA",
                $"{explicacao} Como o valor é alto, um funcionário da NOSSA confirma antes do pagamento."),
            _ => ($"Vai receber {decisao.Total.ToValor()} AOA", $"{explicacao} O pagamento está autorizado.")
        };
        await notificacaoService.NotificarAsync(apolice,
            decisao.Total > 0 ? TipoNotificacao.Indemnizacao : TipoNotificacao.SemIndemnizacao, titulo, mensagem, ct);

        await auditoria.RegistarSistemaAsync(AccoesAuditoria.CalcularIndemnizacao, EntidadesAuditoria.Indemnizacao, indemnizacao.Id,
            $"Apólice {apolice.Numero}: {decisao.Total.ToValor()} AOA → {estado.GetDescription()}" +
            (estado == EstadoIndemnizacao.Autorizada ? $" (≤ limite de {produto.LimiteAutorizacaoAutomatica.ToValor()} AOA, regra automática)." :
             estado == EstadoIndemnizacao.AguardaAutorizacao ? $" (> limite de {produto.LimiteAutorizacaoAutomatica.ToValor()} AOA)." : "."), ct);

        if (estado == EstadoIndemnizacao.AguardaAutorizacao)
            await casoRegisto.AbrirAutomaticoAsync(apolice, TipoCaso.IndemnizacaoAcimaDoLimite, PrioridadeCaso.Alta,
                $"Autorizar {decisao.Total.ToValor()} AOA · apólice {apolice.Numero}",
                $"A indemnização calculada ({decisao.Total.ToValor()} AOA) é maior que o limite de autorização automática do produto " +
                $"({produto.LimiteAutorizacaoAutomatica.ToValor()} AOA). Um funcionário tem de autorizar ou suspender o pagamento. " +
                $"O valor vem do índice de chuva e não pode ser alterado. {explicacao}", ct);

        // A decisão final encerra os processos de dados insuficientes que ainda estejam abertos.
        await casoRegisto.AnotarCasosDaApoliceAsync(apolice.Id, TipoCaso.DadosInsuficientes,
            $"Decisão final emitida: {titulo}.", true, EstadoCaso.Decidido, ct);
    }
}
