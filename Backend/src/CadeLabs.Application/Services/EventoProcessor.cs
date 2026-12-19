using System.Text.Json;
using CadeLabs.Application.Calculators;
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
    INotificacaoService notificacaoService,
    IFonteChuvaService fonteChuvaService,
    ICasoRegisto casoRegisto,
    IClock clock,
    IUnitOfWork unitOfWork,
    IParametroActuarialService? parametrosActuariais = null,
    IDadosQualidadeRepository? dadosQualidade = null,
    IParametroActuarialRepository? parametros = null) : IEventoProcessor
{
    public const string EmQuarentena = "LEITURA_EM_QUARENTENA";

    public async Task<IngestaoResponse> ProcessarChuvaAsync(ChuvaInametRequest request, OrigemDados fonte, CancellationToken ct)
    {
        if (request.Data == default)
            throw new DomainException("Indique a data da leitura.");
        if (request.Data > clock.Hoje)
            throw new DomainException("A leitura não pode ser de uma data futura.");
        // Negativa ou acima do máximo diário: guarda-se em quarentena e não conta até o INAMET a confirmar (A.7).
        var quarentena = request.Milimetros < 0m || parametros is not null && SerieIndice.Implausivel(request.Milimetros,
            (await Parametros.LeitorParametros.ObterAsync(parametros, [Parametros.CodigosParametros.QualidadeMaxDiarioMm], clock.Hoje, ct))[Parametros.CodigosParametros.QualidadeMaxDiarioMm].Valor);

        if (request.TemperaturaMinimaC is < -30 or > 60 || request.TemperaturaMaximaC is < -30 or > 60
            || request.TemperaturaMinimaC > request.TemperaturaMaximaC)
            throw new DomainException("Temperatura inválida: entre -30 °C e 60 °C, e a mínima não acima da máxima.");
        var idExterno = string.IsNullOrWhiteSpace(request.IdExterno) ? null : request.IdExterno.Trim();
        if (idExterno is { Length: > 100 })
            throw new DomainException("O idExterno tem no máximo 100 caracteres.");

        var estacao = await ResolverFonteAsync(request, ct);

        // 0. Idempotência por identificador externo (fecho dos dados, D8).
        if (idExterno is not null && await observacaoRepository.GetByIdExternoAsync(fonte, idExterno, ct) is { } ja)
        {
            if (ja.EstacaoId != estacao.Id || ja.Data != request.Data || ja.Milimetros != request.Milimetros)
                throw new ConflitoException("ID_EXTERNO_CONFLITO",
                    $"O idExterno {idExterno} já foi recebido com outra estação, data ou valor ({ja.Data:yyyy-MM-dd}, {ja.Milimetros.ToMm()}). " +
                    "Uma correcção chega com um idExterno novo.");
            return new IngestaoResponse(Guid.Empty, false, estacao.Id, estacao.Nome, request.Data, request.Milimetros, fonte, false,
                $"{request.Milimetros.ToMm()} de chuva: leitura já recebida (idExterno {idExterno}); nada mudou.", [], 0)
                { Duplicado = true, AtrasoHoras = Atraso(ja.ObservadoEm, ja.Data, ja.RecebidoEm) };
        }

        // 1. leitura (upsert por estação+dia)
        var observacao = await observacaoRepository.GetAsync(estacao.Id, request.Data, ct);
        if (quarentena && observacao is { EmQuarentena: false })
            throw new ConflitoException(EmQuarentena, $"{request.Milimetros.ToMm()} num só dia não é plausível e já há uma leitura válida de {observacao.Milimetros.ToMm()} para {request.Data.ToData()}: mantém-se a que está.");
        var anterior = observacao is { EmQuarentena: false } ? observacao.Milimetros : (decimal?)null;
        if (observacao is null)
        {
            observacao = new ObservacaoChuva { EstacaoId = estacao.Id, Data = request.Data };
            await observacaoRepository.AddAsync(observacao, ct);
        }
        observacao.Milimetros = request.Milimetros;
        observacao.EmQuarentena = quarentena;
        observacao.Fonte = fonte;
        observacao.RecebidoEm = clock.AgoraUtc;
        if (idExterno is not null) observacao.IdExterno = idExterno;
        observacao.ObservadoEm = request.ObservadoEm?.ToUniversalTime() ?? observacao.ObservadoEm;
        var temperatura = false;
        if (dadosQualidade is not null && (request.TemperaturaMinimaC is not null || request.TemperaturaMaximaC is not null))
        {
            var t = await dadosQualidade.GetTemperaturaAsync(estacao.Id, request.Data, ct);
            if (t is null) await dadosQualidade.AddTemperaturaAsync(t = new TemperaturaObservada { EstacaoId = estacao.Id, Data = request.Data }, ct);
            (t.MinimaC, t.MaximaC, t.RecebidaEm) = (request.TemperaturaMinimaC, request.TemperaturaMaximaC, clock.AgoraUtc);
            temperatura = true;
        }
        var acumuladoMudou = !quarentena && (anterior ?? 0m) != request.Milimetros;

        // 2. evento (um por fonte+estação/célula+dia; repetir actualiza)
        var descricao = $"Chuva diária · {estacao.Nome} · {request.Data:yyyy-MM-dd}";
        var (evento, novo) = await UpsertEventoAsync(fonte, TipoEvento.ChuvaDiaria, descricao, estacao.Provincia, new
        {
            estacaoId = estacao.Id,
            estacao = estacao.Nome,
            fonteTipo = Mappers.FonteChuvaMapper.Codigo(estacao.Tipo),
            fonteId = estacao.Codigo ?? estacao.Id.ToString(),
            data = request.Data,
            milimetros = request.Milimetros,
            fonte = fonte.ToString()
        }, ct);

        await unitOfWork.SaveChangesAsync(ct);
        if (quarentena)
            return new IngestaoResponse(evento.Id, novo, estacao.Id, estacao.Nome, request.Data, request.Milimetros, fonte, false,
                $"{request.Milimetros.ToMm()} num só dia não é plausível: a leitura fica em quarentena e não conta até o INAMET a confirmar.", [], 0)
                { EmQuarentena = true, AtrasoHoras = Atraso(observacao.ObservadoEm, observacao.Data, observacao.RecebidoEm), TemperaturaGuardada = temperatura };

        // 3. acompanhamento das apólices activas desta estação cujo período contém a data
        var avaliadas = new List<ApoliceAvaliadaResponse>();
        var notificacoes = 0;
        foreach (var apolice in await apoliceRepository.ListActivasByEstacaoAsync(estacao.Id, ct))
        {
            if (request.Data < apolice.PeriodoInicio || request.Data > apolice.PeriodoFim || apolice.PeriodoInicio is not { } ini || apolice.PeriodoFim is not { } fim) continue;
            var leituras = await observacaoRepository.ListAsync(estacao.Id, ini, fim, ct);
            if (AcompanhamentoCalculator.Calcular(apolice, leituras, clock.Hoje) is not { } acompanhamento) continue;
            // Só marcos: avisa na PRIMEIRA leitura do período (não uma notificação por dia).
            if (anterior is null && acompanhamento.DiasComDados == 1
                && await notificacaoService.NotificarAsync(apolice, TipoNotificacao.AlertaChuva, "Primeira leitura de chuva do período",
                    MensagensNotificacao.Chuva(estacao, request.Milimetros, acompanhamento), clock.AgoraUtc, ct))
                notificacoes++;
            avaliadas.Add(new ApoliceAvaliadaResponse(apolice.Id, apolice.Numero, apolice.Estado, acompanhamento));
        }

        // Versões dos parâmetros que decidem o evento: registadas uma vez por evento (repetir o dia não duplica).
        IReadOnlyList<string> avisos = [];
        if (parametrosActuariais is not null && avaliadas.Count > 0)
        {
            var usados = await parametrosActuariais.EmVigorAsync(Parametros.CodigosParametros.Evento, ct);
            avisos = novo
                ? await parametrosActuariais.RegistarUsoAsync(TipoEntidadeParametro.Evento, evento.Id, usados, null, ct)
                : Parametros.RegrasParametro.Avisos(usados);
        }

        await unitOfWork.SaveChangesAsync(ct);

        return new IngestaoResponse(
            evento.Id, novo, estacao.Id, estacao.Nome, request.Data, request.Milimetros, fonte, acumuladoMudou,
            $"{request.Milimetros.ToMm()} de chuva = {request.Milimetros.ToLitros()} litros de água por metro quadrado.",
            avaliadas, notificacoes)
            { Avisos = avisos, AtrasoHoras = Atraso(observacao.ObservadoEm, observacao.Data, observacao.RecebidoEm), TemperaturaGuardada = temperatura };
    }

    /// <summary>Frescura: horas entre a observação (ou o fim do dia observado, 24:00 de Luanda) e a recepção.</summary>
    private decimal Atraso(DateTime? observadoEm, DateOnly data, DateTime recebidoEm)
    {
        var referencia = observadoEm ?? clock.ParaUtc(data.AddDays(1), TimeOnly.MinValue);
        return Math.Max(0m, Math.Round((decimal)(recebidoEm - referencia).TotalHours, 1, MidpointRounding.AwayFromZero));
    }

    /// <summary>Formato 1 (estacaoId) ou formato 2 (fonteTipo + fonteId).</summary>
    private async Task<EstacaoMeteorologica> ResolverFonteAsync(ChuvaInametRequest request, CancellationToken ct)
    {
        if (request.EstacaoId is { } id && id != Guid.Empty)
            return await estacaoRepository.GetByIdAsync(id, ct) ?? throw new NotFoundException("Estação não encontrada.");

        if (string.IsNullOrWhiteSpace(request.FonteId))
            throw new DomainException("Indique a estação (estacaoId) ou a fonte (fonteTipo e fonteId).");
        var tipo = Mappers.FonteChuvaMapper.Ler(request.FonteTipo)
            ?? throw new DomainException("fonteTipo inválido. Use ESTACAO ou CHIRPS_GRADE.");
        var fonteId = request.FonteId.Trim();

        if (tipo == TipoFonteChuva.ChirpsGrade)
        {
            var celula = await fonteChuvaService.GarantirCelulaAsync(fonteId, null, ct);
            await unitOfWork.SaveChangesAsync(ct); // a célula tem de existir antes da leitura
            return celula;
        }
        return (Guid.TryParse(fonteId, out var g) ? await estacaoRepository.GetByIdAsync(g, ct) : null)
               ?? await estacaoRepository.GetByCodigoAsync(fonteId, ct)
               ?? throw new NotFoundException($"Estação \"{fonteId}\" não encontrada. Importe a lista de estações primeiro.");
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
        var (evento, novo) = await UpsertEventoAsync(OrigemDados.Ggpen, TipoEvento.AlertaSeca, descricao, request.Provincia, new
        {
            provincia = request.Provincia.ToString(),
            descricao = texto,
            data = request.Data
        }, ct);

        // O alerta do GGPEN NUNCA entra no cálculo do pagamento: aqui não se chama o motor, não se mexe em leituras
        // nem em avaliações. Só avisa o agricultor e junta o alerta como evidência aos casos abertos (pode subir a prioridade).
        var notificadas = 0;
        foreach (var apolice in await apoliceRepository.ListActivasByProvinciaAsync(request.Provincia, ct))
        {
            var estacao = apolice.EstacaoId is null ? null : await estacaoRepository.GetByIdAsync(apolice.EstacaoId.Value, ct);
            if (await notificacaoService.NotificarAsync(apolice, TipoNotificacao.AlertaSeca,
                    $"Alerta de seca do GGPEN · {request.Data.ToData()}",
                    MensagensNotificacao.AlertaGgpen(provincia, texto, estacao), ct))
                notificadas++;

            // Evidência só nos casos de apólices cuja cobertura inclui a data do alerta (mesma província e data).
            if (request.Data >= apolice.PeriodoInicio && request.Data <= apolice.PeriodoFim)
                await casoRegisto.JuntarEvidenciaGgpenAsync(apolice.Id,
                    $"Evidência externa: alerta de seca do GGPEN em {provincia} a {request.Data.ToData()} — {texto}. " +
                    "Não altera o valor calculado (o pagamento depende só do índice de chuva).",
                    $"Alerta GGPEN de {request.Data.ToData()} em {provincia}", ct);
        }

        await unitOfWork.SaveChangesAsync(ct);
        return new AlertaResponse(evento.Id, novo, request.Provincia, provincia, request.Data, texto, notificadas,
            "O alerta do GGPEN é só um aviso: não altera o cálculo nem paga nada. O pagamento depende apenas da chuva na referência da apólice (estação INAMET ou, sem estação, satélite CHIRPS).");
    }

    public async Task<IReadOnlyList<EventoResponse>> ListEventosAsync(int limit, CancellationToken ct) =>
        (await eventoRepository.ListRecentesAsync(Math.Clamp(limit, 1, 200), ct))
            .Select(ToResponse)
            .ToList();

    internal static EventoResponse ToResponse(EventoRecebido e) =>
        new(e.Id, e.Fonte, e.Tipo, e.Provincia, e.Descricao, e.PayloadJson, e.RecebidoEm);

    private async Task<(EventoRecebido Evento, bool Novo)> UpsertEventoAsync(
        OrigemDados fonte, TipoEvento tipo, string descricao, Provincia provincia, object payload, CancellationToken ct)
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
