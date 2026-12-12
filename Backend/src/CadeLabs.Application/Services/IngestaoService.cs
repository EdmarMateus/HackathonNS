using System.Text.Json;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Notificacoes;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;

namespace CadeLabs.Application.Services;

/// <summary>
/// Serviço de recepção de dados: grava a leitura (upsert por estação+dia), regista o evento recebido,
/// corre o motor paramétrico nas apólices activas da estação e avisa o agricultor.
/// </summary>
public class IngestaoService(
    IEstacaoMeteorologicaRepository estacaoRepository,
    IObservacaoChuvaRepository observacaoRepository,
    IEventoRecebidoRepository eventoRepository,
    IApoliceRepository apoliceRepository,
    IProdutoSeguroRepository produtoRepository,
    IMotorParametricoService motor,
    INotificacaoService notificacaoService,
    IClock clock,
    IUnitOfWork unitOfWork) : IIngestaoService
{
    public const decimal MaximoMmPorDia = 500m;

    public async Task<IngestaoResponse> ReceberChuvaAsync(ChuvaRecebidaRequest request, CancellationToken ct)
    {
        if (request.Data == default)
            throw new DomainException("Indique a data da leitura.");
        if (request.Data > clock.Hoje)
            throw new DomainException("A leitura não pode ser de uma data futura.");
        if (request.Milimetros < 0)
            throw new DomainException("A chuva não pode ser negativa.");
        if (request.Milimetros > MaximoMmPorDia)
            throw new DomainException($"Leitura inválida: mais de {MaximoMmPorDia.ToMm()} num só dia.");
        if (!Enum.IsDefined(request.Fonte))
            throw new DomainException("A fonte dos dados é inválida.");

        var estacao = await estacaoRepository.GetByIdAsync(request.EstacaoId, ct)
            ?? throw new NotFoundException("Estação não encontrada.");

        // 1. leitura: upsert por (estação, dia)
        var observacao = await observacaoRepository.GetAsync(estacao.Id, request.Data, ct);
        if (observacao is null)
        {
            observacao = new ObservacaoChuva { EstacaoId = estacao.Id, Data = request.Data };
            await observacaoRepository.AddAsync(observacao, ct);
        }
        observacao.Milimetros = request.Milimetros;
        observacao.Fonte = request.Fonte;
        observacao.RecebidoEm = clock.AgoraUtc;

        // 2. evento recebido: um por (fonte, estação, dia); repetir actualiza em vez de duplicar
        var descricao = $"Chuva diária · {estacao.Nome} · {request.Data:yyyy-MM-dd}";
        var evento = await eventoRepository.GetAsync(request.Fonte, TipoEvento.ChuvaDiaria, descricao, ct);
        var eventoNovo = evento is null;
        if (evento is null)
        {
            evento = new EventoRecebido { Fonte = request.Fonte, Tipo = TipoEvento.ChuvaDiaria, Descricao = descricao };
            await eventoRepository.AddAsync(evento, ct);
        }
        evento.Provincia = estacao.Provincia;
        evento.RecebidoEm = clock.AgoraUtc;
        evento.PayloadJson = JsonSerializer.Serialize(new
        {
            estacaoId = estacao.Id,
            estacao = estacao.Nome,
            data = request.Data,
            milimetros = request.Milimetros,
            fonte = request.Fonte.ToString()
        });

        await unitOfWork.SaveChangesAsync(ct);

        // 3. motor paramétrico nas apólices activas desta estação cuja cobertura inclui o dia
        var avaliadas = new List<ApoliceAvaliadaResponse>();
        var notificacoes = 0;
        foreach (var apolice in await apoliceRepository.ListActivasByEstacaoAsync(estacao.Id, ct))
        {
            var produto = apolice.ProdutoId is null ? null : await produtoRepository.GetByIdAsync(apolice.ProdutoId.Value, ct);
            if (produto is null || produto.Fases.Count == 0)
                continue;

            var s = apolice.DataSementeira;
            if (request.Data < s.AddDays(produto.Fases.Min(f => f.DiaInicio)) || request.Data > s.AddDays(produto.Fases.Max(f => f.DiaFim)))
                continue;

            var instante = clock.AgoraUtc; // a notificação da chuva fica antes das de fecho de fase
            var fases = await motor.AvaliarApoliceAsync(apolice, ct);

            var faseDoDia = fases.FirstOrDefault(f => request.Data >= f.DataInicio && request.Data <= f.DataFim);
            var fase = faseDoDia is null ? null : produto.Fases.First(f => f.Id == faseDoDia.FaseId);
            if (await notificacaoService.NotificarAsync(apolice, TipoNotificacao.AlertaChuva,
                    $"Chuva de {request.Data.ToData()}",
                    MensagensNotificacao.Chuva(estacao, request.Milimetros, fase, faseDoDia?.AcumuladoMm), instante, ct))
                notificacoes++;

            avaliadas.Add(new ApoliceAvaliadaResponse(apolice.Id, apolice.Numero, apolice.Estado, fases));
        }

        await unitOfWork.SaveChangesAsync(ct);

        return new IngestaoResponse(
            evento.Id, eventoNovo, estacao.Id, estacao.Nome, request.Data, request.Milimetros, request.Fonte,
            $"{request.Milimetros.ToMm()} de chuva = {request.Milimetros.ToLitros()} litros de água por metro quadrado.",
            avaliadas, notificacoes);
    }

    public async Task<IReadOnlyList<EventoResponse>> ListEventosAsync(int limite, CancellationToken ct) =>
        (await eventoRepository.ListRecentesAsync(Math.Clamp(limite, 1, 200), ct))
            .Select(e => new EventoResponse(e.Id, e.Fonte, e.Tipo, e.Provincia, e.Descricao, e.PayloadJson, e.RecebidoEm))
            .ToList();
}
