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
/// Recepção de dados. Chuva (INAMET): upsert da leitura por estação+dia, evento recebido, recálculo das
/// apólices activas da estação cuja janela contém a data e notificações. Alerta (GGPEN): só avisa.
/// </summary>
public class EventoProcessor(
    IEstacaoMeteorologicaRepository estacaoRepository,
    IObservacaoChuvaRepository observacaoRepository,
    IEventoRecebidoRepository eventoRepository,
    IApoliceRepository apoliceRepository,
    IProdutoSeguroRepository produtoRepository,
    IMotorParametricoService motor,
    INotificacaoService notificacaoService,
    IClock clock,
    IUnitOfWork unitOfWork) : IEventoProcessor
{
    public const decimal MaximoMmPorDia = 500m;

    public async Task<IngestaoResponse> ProcessarChuvaAsync(ChuvaInametRequest request, FonteDados fonte, CancellationToken ct)
    {
        if (request.Data == default)
            throw new DomainException("Indique a data da leitura.");
        if (request.Data > clock.Hoje)
            throw new DomainException("A leitura não pode ser de uma data futura.");
        if (request.Milimetros < 0)
            throw new DomainException("A chuva não pode ser negativa.");
        if (request.Milimetros > MaximoMmPorDia)
            throw new DomainException($"Leitura inválida: mais de {MaximoMmPorDia.ToMm()} num só dia.");

        var estacao = await estacaoRepository.GetByIdAsync(request.EstacaoId, ct)
            ?? throw new NotFoundException("Estação não encontrada.");

        // 1. leitura (upsert por estação+dia)
        var observacao = await observacaoRepository.GetAsync(estacao.Id, request.Data, ct);
        var anterior = observacao?.Milimetros;
        if (observacao is null)
        {
            observacao = new ObservacaoChuva { EstacaoId = estacao.Id, Data = request.Data };
            await observacaoRepository.AddAsync(observacao, ct);
        }
        observacao.Milimetros = request.Milimetros;
        observacao.Fonte = fonte;
        observacao.RecebidoEm = clock.AgoraUtc;
        var acumuladoMudou = (anterior ?? 0m) != request.Milimetros;

        // 2. evento (um por fonte+estação+dia; repetir actualiza)
        var descricao = $"Chuva diária · {estacao.Nome} · {request.Data:yyyy-MM-dd}";
        var (evento, novo) = await UpsertEventoAsync(fonte, TipoEvento.ChuvaDiaria, descricao, estacao.Provincia, new
        {
            estacaoId = estacao.Id,
            estacao = estacao.Nome,
            data = request.Data,
            milimetros = request.Milimetros,
            fonte = fonte.ToString()
        }, ct);

        await unitOfWork.SaveChangesAsync(ct);

        // 3. recálculo das apólices activas desta estação cuja janela contém a data
        var avaliadas = new List<ApoliceAvaliadaResponse>();
        var notificacoes = 0;
        foreach (var apolice in await apoliceRepository.ListActivasByEstacaoAsync(estacao.Id, ct))
        {
            var produto = apolice.ProdutoId is null ? null : await produtoRepository.GetByIdAsync(apolice.ProdutoId.Value, ct);
            var fase = produto?.Fases.FirstOrDefault(f =>
                request.Data >= apolice.DataSementeira.AddDays(f.DiaInicio) && request.Data <= apolice.DataSementeira.AddDays(f.DiaFim));
            if (fase is null)
                continue;

            var instante = clock.AgoraUtc; // a notificação da chuva fica antes das de fecho
            var fases = await motor.AvaliarApoliceAsync(apolice, ct);

            if (acumuladoMudou)
            {
                var avaliacao = fases.First(f => f.FaseId == fase.Id);
                if (await notificacaoService.NotificarAsync(apolice, TipoNotificacao.AlertaChuva,
                        $"Chuva de {request.Data.ToData()}",
                        MensagensNotificacao.Chuva(estacao, request.Milimetros, fase, avaliacao.AcumuladoMm), instante, ct))
                    notificacoes++;
            }

            avaliadas.Add(new ApoliceAvaliadaResponse(apolice.Id, apolice.Numero, apolice.Estado, fases));
        }

        await unitOfWork.SaveChangesAsync(ct);

        return new IngestaoResponse(
            evento.Id, novo, estacao.Id, estacao.Nome, request.Data, request.Milimetros, fonte, acumuladoMudou,
            $"{request.Milimetros.ToMm()} de chuva = {request.Milimetros.ToLitros()} litros de água por metro quadrado.",
            avaliadas, notificacoes);
    }

    public async Task<AlertaResponse> ProcessarAlertaGgpenAsync(AlertaGgpenRequest request, CancellationToken ct)
    {
        if (!Enum.IsDefined(request.Provincia))
            throw new DomainException("A província é inválida.");
        var texto = request.Descricao?.Trim();
        if (string.IsNullOrWhiteSpace(texto) || texto.Length > 300)
            throw new DomainException("Indique a descrição do alerta (máximo 300 caracteres).");
        if (request.Data == default)
            throw new DomainException("Indique a data do alerta.");

        var provincia = request.Provincia.GetDescription();
        var descricao = $"Alerta de seca · {provincia} · {request.Data:yyyy-MM-dd} · {texto}";
        var (evento, novo) = await UpsertEventoAsync(FonteDados.Ggpen, TipoEvento.AlertaSeca, descricao, request.Provincia, new
        {
            provincia = request.Provincia.ToString(),
            descricao = texto,
            data = request.Data
        }, ct);

        var notificadas = 0;
        foreach (var apolice in await apoliceRepository.ListActivasByProvinciaAsync(request.Provincia, ct))
        {
            var estacao = apolice.EstacaoId is null ? null : await estacaoRepository.GetByIdAsync(apolice.EstacaoId.Value, ct);
            if (await notificacaoService.NotificarAsync(apolice, TipoNotificacao.AlertaSeca,
                    $"Alerta de seca do GGPEN · {request.Data.ToData()}",
                    MensagensNotificacao.AlertaGgpen(provincia, texto, estacao), ct))
                notificadas++;
        }

        await unitOfWork.SaveChangesAsync(ct);
        return new AlertaResponse(evento.Id, novo, request.Provincia, provincia, request.Data, texto, notificadas,
            "O alerta do GGPEN é só um aviso: não altera o cálculo nem paga nada. O pagamento depende apenas da chuva medida pelo INAMET.");
    }

    public async Task<IReadOnlyList<EventoResponse>> ListEventosAsync(int limit, CancellationToken ct) =>
        (await eventoRepository.ListRecentesAsync(Math.Clamp(limit, 1, 200), ct))
            .Select(ToResponse)
            .ToList();

    internal static EventoResponse ToResponse(EventoRecebido e) =>
        new(e.Id, e.Fonte, e.Tipo, e.Provincia, e.Descricao, e.PayloadJson, e.RecebidoEm);

    private async Task<(EventoRecebido Evento, bool Novo)> UpsertEventoAsync(
        FonteDados fonte, TipoEvento tipo, string descricao, Provincia provincia, object payload, CancellationToken ct)
    {
        descricao = descricao.Length > 500 ? descricao[..500] : descricao;
        var evento = await eventoRepository.GetAsync(fonte, tipo, descricao, ct);
        var novo = evento is null;
        if (evento is null)
        {
            evento = new EventoRecebido { Fonte = fonte, Tipo = tipo, Descricao = descricao };
            await eventoRepository.AddAsync(evento, ct);
        }
        evento.Provincia = provincia;
        evento.RecebidoEm = clock.AgoraUtc;
        evento.PayloadJson = JsonSerializer.Serialize(payload);
        return (evento, novo);
    }
}
