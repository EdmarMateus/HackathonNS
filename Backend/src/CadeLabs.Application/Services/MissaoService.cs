using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Seguranca;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;

namespace CadeLabs.Application.Services;

/// <summary>
/// Missões do Inspector (T3). Gestor e Operador criam, vêem todas e cancelam; o Inspector vê, inicia e conclui só as suas
/// (as de outro Inspector dão 404). O relatório é só informação: não toca em decisões nem em eventos de sinistro.
/// </summary>
public class MissaoService(
    IMissaoRepository missoes,
    IUtilizadorRepository utilizadores,
    IParcelaRepository parcelas,
    IFazendaRepository fazendas,
    IEventoSinistroRepository eventos,
    IAuditoriaService auditoria,
    IActorContext actor,
    IClock clock,
    IUnitOfWork unitOfWork,
    IAccoesDisponiveis accoes,
    IAnexoRepository? anexos = null,
    Configuracao.OpcoesCampo? campo = null,
    IAvisosInspectorService? avisos = null) : IMissaoService
{
    public const string EstadoInvalido = "MISSAO_ESTADO_INVALIDO";
    public const int RelatorioMinimo = 20;
    private const int LimiteListagem = 500;

    public async Task<MissaoResponse> CriarAsync(CriarMissaoRequest request, CancellationToken ct, Guid? propostaId = null)
    {
        var erros = new Dictionary<string, string[]>();
        if (!Enum.IsDefined(request.Tipo)) erros["tipo"] = ["Tipo de missão desconhecido."];
        if (request.Tipo == TipoMissao.VerificacaoDeEvento && request.EventoSinistroId is null)
            erros["eventoSinistroId"] = ["Indique o evento de sinistro a verificar."];
        if (request.DataLimite < clock.Hoje) erros["dataLimite"] = ["A data limite não pode ser no passado."];
        var instrucoes = request.Instrucoes?.Trim() ?? string.Empty;
        if (instrucoes.Length == 0) erros["instrucoes"] = ["As instruções são obrigatórias."];
        if (instrucoes.Length > 2000) erros["instrucoes"] = ["No máximo 2000 caracteres."];
        var objectivo = request.Objectivo?.Trim();
        if (request.Tipo == TipoMissao.Outro && string.IsNullOrWhiteSpace(objectivo))
            erros["objectivo"] = ["Indique o tipo ou objectivo da intervenção."];
        if (objectivo?.Length > 1000) erros["objectivo"] = ["No máximo 1000 caracteres."];
        if (erros.Count > 0) throw new ValidacaoException("MISSAO_INVALIDA", "Dados da missão inválidos.", erros);

        var inspector = await utilizadores.GetByIdAsync(request.InspectorId, ct);
        if (inspector is null || inspector.Perfil != PerfilUtilizador.Inspector || inspector.Estado != EstadoUtilizador.Activo)
            throw new ValidacaoException("INSPECTOR_INVALIDO", "inspectorId", "O utilizador indicado não é um Inspector activo.");
        var parcela = await parcelas.GetByIdAsync(request.ParcelaId, ct) ?? throw new NotFoundException("Parcela não encontrada.");
        if (request.EventoSinistroId is { } eventoId && await eventos.GetByIdAsync(eventoId, ct) is null)
            throw new NotFoundException("Evento de sinistro não encontrado.");

        var missao = new Missao
        {
            Tipo = request.Tipo,
            ParcelaId = parcela.Id,
            PropostaId = propostaId,
            EventoSinistroId = request.EventoSinistroId,
            InspectorId = inspector.Id,
            CriadaPorId = Guid.TryParse(actor.Sub, out var sub) ? sub : null,
            DataLimite = request.DataLimite,
            Instrucoes = instrucoes,
            Objectivo = request.Tipo == TipoMissao.Outro ? objectivo : null,
            CreatedAt = clock.AgoraUtc
        };
        await missoes.AddAsync(missao, ct);
        await auditoria.RegistarAsync("MissaoCriada", nameof(Missao), missao.Id,
            $"{missao.Tipo} na parcela {missao.ParcelaId}, atribuída a {inspector.Id}, até {missao.DataLimite:yyyy-MM-dd}.", ct);
        if (avisos is not null)
            await avisos.AvisarAsync(missao, propostaId is null ? "Nova missão atribuída" : "Nova vistoria de proposta",
                $"Parcela {parcela.Nome}, até {missao.DataLimite:dd/MM/yyyy}. Proponha ao agricultor uma data para a visita.", ct);
        await unitOfWork.SaveChangesAsync(ct);
        return await ToResponseAsync(missao, ct);
    }

    public async Task<IReadOnlyList<MissaoResponse>> ListAsync(Guid? inspectorId, EstadoMissao? estado, TipoMissao? tipo, Guid? parcelaId,
        CancellationToken ct)
    {
        if (actor.Perfil == PerfilActor.Inspector)
            inspectorId = InspectorActual() ?? Guid.Empty;
        else if (!actor.Perfil.EhFuncionarioNossa() && actor.Perfil != PerfilActor.Sistema)
            return [];
        var r = new List<MissaoResponse>();
        foreach (var m in await missoes.ListAsync(inspectorId, estado, tipo, parcelaId, LimiteListagem, ct))
            r.Add(await ToResponseAsync(m, ct));
        return r;
    }

    public async Task<MissaoResponse> GetAsync(Guid id, CancellationToken ct) => await ToResponseAsync(await ObterAsync(id, ct), ct);

    public async Task<MissaoResponse> IniciarAsync(Guid id, CancellationToken ct)
    {
        var missao = await ObterAsync(id, ct);
        ExigirInspectorDono(missao);
        Transitar(missao, EstadoMissao.Atribuida, EstadoMissao.EmCurso);
        missao.IniciadaEm = clock.AgoraUtc;
        await auditoria.RegistarAsync("MissaoIniciada", nameof(Missao), missao.Id, "Atribuida → EmCurso.", ct);
        await unitOfWork.SaveChangesAsync(ct);
        return await ToResponseAsync(missao, ct);
    }

    public async Task<MissaoResponse> RelatorioAsync(Guid id, RelatorioMissaoRequest request, CancellationToken ct)
    {
        var missao = await ObterAsync(id, ct);
        ExigirInspectorDono(missao);
        if (missao.PropostaId is not null) // a NOSSA tem de o poder rever: só o relatório com versões
            throw new ConflitoException(EstadoInvalido, "A vistoria de uma proposta usa PUT /relatorio e POST /relatorio/enviar.");
        var texto = request.Relatorio?.Trim() ?? string.Empty;
        var erros = new Dictionary<string, string[]>();
        if (texto.Length is < RelatorioMinimo or > 8000) erros["relatorio"] = [$"O relatório tem de ter entre {RelatorioMinimo} e 8000 caracteres."];
        if ((request.Latitude is null) != (request.Longitude is null)) erros["latitude"] = ["Indique latitude e longitude, ou nenhuma."];
        if (request.Latitude is < -90 or > 90) erros["latitude"] = ["Latitude fora de -90 a 90."];
        if (request.Longitude is < -180 or > 180) erros["longitude"] = ["Longitude fora de -180 a 180."];
        if (erros.Count > 0) throw new ValidacaoException("RELATORIO_INVALIDO", "Relatório inválido.", erros);

        Transitar(missao, EstadoMissao.EmCurso, EstadoMissao.Concluida);
        missao.Relatorio = texto;
        missao.RelatorioLatitude = request.Latitude;
        missao.RelatorioLongitude = request.Longitude;
        missao.ConcluidaEm = clock.AgoraUtc;
        await auditoria.RegistarAsync("MissaoConcluida", nameof(Missao), missao.Id,
            $"EmCurso → Concluida. Relatório com {texto.Length} caracteres{(request.Latitude is null ? "" : ", com ponto")}.", ct);
        await unitOfWork.SaveChangesAsync(ct);
        return await ToResponseAsync(missao, ct);
    }

    public async Task<MissaoResponse> CancelarAsync(Guid id, CancelarMissaoRequest request, CancellationToken ct)
    {
        var motivo = request.Motivo?.Trim() ?? string.Empty;
        if (motivo.Length is < 3 or > 500)
            throw new ValidacaoException("MOTIVO_OBRIGATORIO", "motivo", "Indique o motivo (3 a 500 caracteres).");
        var missao = await ObterAsync(id, ct);
        var antes = missao.Estado;
        if (antes is not (EstadoMissao.Atribuida or EstadoMissao.EmCurso))
            throw new ConflitoException(EstadoInvalido, $"Uma missão {antes} não pode ser cancelada.");
        missao.Estado = EstadoMissao.Cancelada;
        missao.MotivoCancelamento = motivo;
        missao.UpdatedAt = clock.AgoraUtc;
        await auditoria.RegistarAsync("MissaoCancelada", nameof(Missao), missao.Id, $"{antes} → Cancelada. Motivo: {motivo}", ct);
        if (avisos is not null) await avisos.AvisarAsync(missao, $"Missão {missao.Referencia} cancelada", $"Motivo: {motivo}", ct);
        await unitOfWork.SaveChangesAsync(ct);
        return await ToResponseAsync(missao, ct);
    }

    private Guid? InspectorActual() => Guid.TryParse(actor.Sub, out var id) ? id : null;

    /// <summary>O Inspector só chega às suas missões; as de outro dão 404 (não revela que existem).</summary>
    private async Task<Missao> ObterAsync(Guid id, CancellationToken ct)
    {
        var missao = await missoes.GetByIdAsync(id, ct);
        if (missao is null || !PodeVer(missao))
            throw new NotFoundException("Missão não encontrada.");
        return missao;
    }

    private bool PodeVer(Missao m) => actor.Perfil switch
    {
        PerfilActor.Inspector => InspectorActual() == m.InspectorId,
        PerfilActor.Agricultor => false,
        _ => true
    };

    private void ExigirInspectorDono(Missao m)
    {
        if (actor.Perfil != PerfilActor.Inspector || InspectorActual() != m.InspectorId)
            throw new NotFoundException("Missão não encontrada.");
    }

    private void Transitar(Missao m, EstadoMissao de, EstadoMissao para)
    {
        if (m.Estado != de)
            throw new ConflitoException(EstadoInvalido, $"Só uma missão {de} pode passar a {para} (está {m.Estado}).");
        m.Estado = para;
        m.UpdatedAt = clock.AgoraUtc;
    }

    private async Task<MissaoResponse> ToResponseAsync(Missao m, CancellationToken ct)
    {
        var inspector = await utilizadores.GetByIdAsync(m.InspectorId, ct);
        var evidencias = anexos is null ? 0 : await anexos.ContarAsync(DonoAnexo.Missao, m.Id, ct);
        ParcelaMissaoResponse? parcela = null;
        if (await parcelas.GetByIdAsync(m.ParcelaId, ct) is { } p && await fazendas.GetByIdAsync(p.FazendaId, ct) is { } f)
            parcela = new ParcelaMissaoResponse(p.Id, p.Nome, f.Nome, FazendaService.ToLocalizacaoResponse(f.Localizacao), p.Cultura, p.AreaHectares);
        return new MissaoResponse(m.Id, m.Tipo, m.Estado, m.ParcelaId, m.EventoSinistroId, m.InspectorId, inspector?.NomeCompleto,
            m.CriadaPorId, m.DataLimite, m.Instrucoes, m.Relatorio, m.RelatorioLatitude, m.RelatorioLongitude, m.MotivoCancelamento,
            m.CreatedAt, m.IniciadaEm, m.ConcluidaEm, parcela, accoes.DaMissao(m))
        {
            Referencia = m.Referencia, CasoId = m.CasoId, PropostaId = m.PropostaId, Objectivo = m.Objectivo, DataProposta = m.DataProposta, EstadoVisita = m.EstadoVisita,
            MotivoVisita = m.MotivoVisita, PreparadaEm = m.PreparacaoEm, Preparacao = RegrasMissaoCampo.Preparacao(m),
            Impedimento = RegrasMissaoCampo.Impedimento(m), CheckIn = RegrasMissaoCampo.CheckIn(m, (campo ?? new()).RaioCheckInMetros),
            EstadoRelatorio = m.EstadoRelatorio, Evidencias = evidencias, Passos = RegrasMissaoCampo.Passos(m, evidencias)
        };
    }
}
