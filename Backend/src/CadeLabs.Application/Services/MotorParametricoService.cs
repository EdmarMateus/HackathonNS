using CadeLabs.Application.Calculators;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Mappers;
using CadeLabs.Application.Notificacoes;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;

namespace CadeLabs.Application.Services;

public class MotorParametricoService(
    IProdutoSeguroRepository produtoRepository,
    IEstacaoMeteorologicaRepository estacaoRepository,
    IObservacaoChuvaRepository observacaoRepository,
    IAvaliacaoFaseRepository avaliacaoRepository,
    IIndemnizacaoRepository indemnizacaoRepository,
    INotificacaoService notificacaoService,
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
        var avaliacoes = (await avaliacaoRepository.ListByApoliceAsync(apolice.Id, ct)).ToList();
        var respostas = new List<AvaliacaoFaseResponse>();

        foreach (var fase in fases)
        {
            var avaliacao = avaliacoes.FirstOrDefault(a => a.FaseId == fase.Id);
            if (avaliacao?.Estado == EstadoAvaliacaoFase.Fechada)
            {
                respostas.Add(AvaliacaoFaseMapper.ToResponse(fase, avaliacao, s, apolice.Capital, leituras));
                continue;
            }

            var r = IndiceChuvaCalculator.Avaliar(
                fase, apolice.Capital, s, leituras.Select(l => (l.Data, l.Milimetros)), clock.Hoje, estacao.Nome);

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
            avaliacao.Severidade = r.Severidade;
            avaliacao.ValorCalculado = r.ValorCalculado;
            avaliacao.Explicacao = r.Explicacao;
            avaliacao.PassosJson = AvaliacaoFaseMapper.SerializarPassos(r.Passos);

            if (r.Estado == EstadoAvaliacaoFase.Fechada)
                await notificacaoService.NotificarAsync(apolice,
                    r.ValorCalculado > 0 ? TipoNotificacao.Indemnizacao : TipoNotificacao.SemIndemnizacao,
                    $"{fase.Nome} terminou", r.Explicacao, ct);

            respostas.Add(AvaliacaoFaseMapper.ToResponse(fase, r, leituras));
        }

        var todasFechadas = fases.All(f =>
            avaliacoes.Any(a => a.FaseId == f.Id && a.Estado == EstadoAvaliacaoFase.Fechada));
        if (apolice.Estado == EstadoApolice.Activa && todasFechadas)
            await EncerrarAsync(apolice, fases, avaliacoes, ct);

        await unitOfWork.SaveChangesAsync(ct);
        return respostas;
    }

    private async Task EncerrarAsync(Apolice apolice, List<FaseCobertura> fases, List<AvaliacaoFase> avaliacoes, CancellationToken ct)
    {
        apolice.Estado = EstadoApolice.Encerrada;

        var total = avaliacoes.Sum(a => a.ValorCalculado);
        var linhas = string.Join(" ", fases.Select(f => MensagensNotificacao.LinhaFase(f, avaliacoes.First(a => a.FaseId == f.Id))));
        var explicacao = total > 0
            ? $"{linhas} Total a receber: {total.ToValor()} AOA."
            : $"Choveu o suficiente em todas as fases. {linhas} O seguro só paga quando a chuva fica abaixo do gatilho, por isso não há indemnização.";

        var indemnizacao = await indemnizacaoRepository.GetByApoliceAsync(apolice.Id, ct);
        if (indemnizacao is null)
        {
            indemnizacao = new Indemnizacao { ApoliceId = apolice.Id };
            await indemnizacaoRepository.AddAsync(indemnizacao, ct);
        }

        indemnizacao.ValorCalculado = total;
        indemnizacao.Estado = total > 0 ? EstadoIndemnizacao.Calculada : EstadoIndemnizacao.SemDireito;
        indemnizacao.Explicacao = explicacao;
        indemnizacao.CalculadaEm = clock.AgoraUtc;

        await notificacaoService.NotificarAsync(apolice,
            total > 0 ? TipoNotificacao.Indemnizacao : TipoNotificacao.SemIndemnizacao,
            total > 0 ? $"Vai receber {total.ToValor()} AOA" : "Este ano não há indemnização",
            explicacao, ct);
    }
}
