using System.Text.Json;
using CadeLabs.Application.Auditoria;
using CadeLabs.Application.Configuracao;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Seguranca;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;
using CadeLabs.Domain.Regras;

namespace CadeLabs.Application.Services;

/// <summary>B1, B2, B4, B6: visita, preparação, check-in, relatório com versões e revisão, e contacto autorizado.</summary>
public interface IMissaoCampoService
{
    Task<MissaoResponse> ProporVisitaAsync(Guid id, ProporVisitaRequest request, CancellationToken ct);
    Task<MissaoResponse> ResponderVisitaAsync(Guid id, ResponderVisitaRequest request, CancellationToken ct);
    Task<MissaoResponse> PrepararAsync(Guid id, PreparacaoVisitaRequest request, CancellationToken ct);
    Task<CheckInResponse> CheckInAsync(Guid id, CheckInRequest request, CancellationToken ct);
    /// <summary>A visita não se pôde fazer: a missão continua, mas a data tem de ser marcada de novo.</summary>
    Task<MissaoResponse> RegistarImpedimentoAsync(Guid id, ImpedimentoVisitaRequest request, CancellationToken ct);
    Task<RelatorioMissaoV2Response> GuardarRelatorioAsync(Guid id, RelatorioMissaoV2Request request, CancellationToken ct);
    Task<RelatorioMissaoV2Response> EnviarRelatorioAsync(Guid id, CancellationToken ct);
    Task<RelatorioMissaoV2Response> RelatorioAsync(Guid id, CancellationToken ct);
    Task<RelatorioMissaoV2Response> ReverRelatorioAsync(Guid id, RevisaoRelatorioRequest request, CancellationToken ct);
    Task<ContactoMissaoResponse> ContactoAsync(Guid id, CancellationToken ct);
    Task<SincronizacaoEstadoResponse> SincronizacaoAsync(CancellationToken ct);
}

/// <summary>Regras puras da missão no campo (passos e check-in).</summary>
public static class RegrasMissaoCampo
{
    public static bool RelatorioFechado(Missao m) => m.EstadoRelatorio is EstadoRelatorioMissao.Enviado or EstadoRelatorioMissao.Aprovado;

    /// <summary>Os seis passos do ecrã do Inspector, calculados do estado da missão e do número de evidências.</summary>
    public static IReadOnlyList<PassoMissaoResponse> Passos(Missao m, int evidencias)
    {
        var legado = m.Estado == EstadoMissao.Concluida && m.EstadoRelatorio is null; // relatório pela rota antiga
        var relatorioFeito = legado || RelatorioFechado(m);
        var estados = new Dictionary<PassoMissao, EstadoPasso>
        {
            [PassoMissao.DetalheMissao] = m.EstadoVisita is not null || m.IniciadaEm is not null || relatorioFeito ? EstadoPasso.Concluido : EstadoPasso.EmCurso,
            [PassoMissao.PreparacaoVisita] = m.PreparacaoEm is not null || relatorioFeito ? EstadoPasso.Concluido
                : m.EstadoVisita is not null ? EstadoPasso.EmCurso : EstadoPasso.PorIniciar,
            [PassoMissao.VisitaCampo] = VisitaFeita(m) || relatorioFeito ? EstadoPasso.Concluido
                : m.PreparacaoEm is not null || m.EstadoVisita == EstadoVisita.Confirmada ? EstadoPasso.EmCurso : EstadoPasso.PorIniciar,
            [PassoMissao.Evidencias] = relatorioFeito && (evidencias > 0 || legado) ? EstadoPasso.Concluido
                : evidencias > 0 || VisitaFeita(m) ? EstadoPasso.EmCurso : EstadoPasso.PorIniciar,
            [PassoMissao.Relatorio] = relatorioFeito ? EstadoPasso.Concluido
                : m.EstadoRelatorio is not null ? EstadoPasso.EmCurso : EstadoPasso.PorIniciar,
            [PassoMissao.Complementos] = m.EstadoRelatorio == EstadoRelatorioMissao.Aprovado ? EstadoPasso.Concluido
                : m.EstadoRelatorio == EstadoRelatorioMissao.ComplementoPedido ? EstadoPasso.EmCurso : EstadoPasso.PorIniciar
        };
        return estados.OrderBy(kv => kv.Key)
            .Select(kv => new PassoMissaoResponse(kv.Key, kv.Key.GetDescription(), kv.Value, kv.Value.GetDescription())).ToList();
    }

    /// <summary>Houve check-in e nenhum impedimento depois dele.</summary>
    public static bool VisitaFeita(Missao m) => m.CheckInEm is not null && m.ImpedimentoEm is null;

    private static readonly JsonSerializerOptions JsonWeb = new(JsonSerializerDefaults.Web);

    public static PreparacaoVisitaResponse? Preparacao(Missao m)
    {
        if (string.IsNullOrEmpty(m.PreparacaoJson)) return null;
        try { return JsonSerializer.Deserialize<PreparacaoVisitaResponse>(m.PreparacaoJson, JsonWeb) is { Checklist: not null } p ? p : null; }
        catch (JsonException) { return null; } // formato antigo: só fica a data
    }

    public static ImpedimentoVisitaResponse? Impedimento(Missao m) =>
        m.ImpedimentoTipo is { } t && m.ImpedimentoEm is { } em ? new(t, t.GetDescription(), m.ImpedimentoDescricao ?? "", em) : null;

    public static CheckInResponse? CheckIn(Missao m, int raioM) =>
        m.ImpedimentoEm is null && m.CheckInEm is { } em && m.CheckInLatitude is { } lat && m.CheckInLongitude is { } lon
            ? new CheckInResponse(em, lat, lon, m.CheckInPrecisaoM, m.CheckInDistanciaM, raioM, m.CheckInForaDoRaio == true,
                m.CheckInForaDoRaio == true ? $"Check-in a {m.CheckInDistanciaM:0} m da parcela (raio {raioM} m): confirme o local." :
                m.CheckInDistanciaM is null ? "A fazenda não tem coordenadas: a distância não foi verificada." : null)
            : null;
}

public class MissaoCampoService(
    IMissaoRepository missoes,
    IMissaoService missaoService,
    IParcelaRepository parcelas,
    IFazendaRepository fazendas,
    IAgricultorRepository agricultores,
    IRelatorioMissaoRepository relatorios,
    INotificacaoService notificacoes,
    IIdempotenciaService idempotencia,
    IAuditoriaService auditoria,
    IActorContext actor,
    IClock clock,
    IUnitOfWork unitOfWork,
    OpcoesCampo? opcoes = null,
    IVistoriaPropostaService? vistorias = null,
    IAvisosInspectorService? avisos = null) : IMissaoCampoService
{
    public const string RelatorioJaEnviado = "RELATORIO_JA_ENVIADO";
    public const string RelatorioIncompleto = "RELATORIO_INCOMPLETO";
    public const string VisitaPorFazer = "VISITA_POR_FAZER";
    public const string DadosNaoConfirmados = "DADOS_NAO_CONFIRMADOS";
    public const string ContactoIndisponivel = "CONTACTO_INDISPONIVEL";
    public static readonly string[] TiposAnexo = ["image/jpeg", "image/png", "image/webp"];
    private readonly OpcoesCampo _opcoes = opcoes ?? new OpcoesCampo();

    public async Task<MissaoResponse> ProporVisitaAsync(Guid id, ProporVisitaRequest request, CancellationToken ct)
    {
        var missao = await DoInspectorAsync(id, ct);
        ExigirActiva(missao);
        if (request.Data is not { } data || data.ToUniversalTime() <= clock.AgoraUtc)
            throw new ValidacaoException("VISITA_INVALIDA", "data", "Indique uma data futura para a visita (ISO 8601 UTC).");
        if (DateOnly.FromDateTime(data.ToUniversalTime()) > missao.DataLimite)
            throw new ValidacaoException("VISITA_INVALIDA", "data", $"A visita tem de ser até ao prazo da missão ({missao.DataLimite:yyyy-MM-dd}).");
        var motivo = Cortar(request.Motivo?.Trim(), 500);
        // Reenviar a data que o agricultor pediu (Reagendada) confirma-a; qualquer outra data é nova proposta.
        var aceitaReagendamento = missao.EstadoVisita == EstadoVisita.Reagendada && missao.DataProposta == data.ToUniversalTime();
        missao.DataProposta = data.ToUniversalTime();
        missao.EstadoVisita = aceitaReagendamento ? EstadoVisita.Confirmada : EstadoVisita.Proposta;
        missao.MotivoVisita = motivo;
        missao.UpdatedAt = clock.AgoraUtc;
        var ctx = await ContextoAsync(missao, ct);
        await auditoria.RegistarAsync(AccoesAuditoria.ProporVisita, nameof(Missao), missao.Id, $"Visita proposta para {missao.DataProposta:yyyy-MM-ddTHH:mmZ}.", ct);
        if (ctx is { } c)
            await notificacoes.NotificarAgricultorAsync(c.Agricultor, null, TipoNotificacao.Visita, $"Visita ao campo: {missao.Referencia}",
                $"O inspector propõe visitar a parcela {c.Parcela} a {missao.DataProposta:yyyy-MM-dd HH:mm} (UTC). Confirme ou proponha outra data.", ct);
        await unitOfWork.SaveChangesAsync(ct);
        return await missaoService.GetAsync(missao.Id, ct);
    }

    public async Task<MissaoResponse> ResponderVisitaAsync(Guid id, ResponderVisitaRequest request, CancellationToken ct)
    {
        var missao = await missoes.GetByIdAsync(id, ct) ?? throw new NotFoundException("Missão não encontrada.");
        var ctx = await ContextoAsync(missao, ct);
        // O agricultor só responde às visitas das suas parcelas; o staff pode registar a resposta (por telefone). Outro: 404.
        var podeResponder = actor.Perfil.EhFuncionarioNossa() || (actor.Perfil == PerfilActor.Agricultor && ctx?.Agricultor == actor.AgricultorId);
        if (!podeResponder || ctx is null) throw new NotFoundException("Missão não encontrada.");
        ExigirActiva(missao);
        if (missao.EstadoVisita is not (EstadoVisita.Proposta or EstadoVisita.Reagendada))
            throw new ConflitoException(MissaoService.EstadoInvalido, "Não há uma visita proposta à espera de resposta.");
        var motivo = Cortar(request.Motivo?.Trim(), 500);
        string resumo;
        if (request.Aceitar == true)
        {
            missao.EstadoVisita = EstadoVisita.Confirmada;
            resumo = $"Visita confirmada para {missao.DataProposta:yyyy-MM-ddTHH:mmZ}.";
        }
        else if (request.NovaData is { } nova)
        {
            if (nova.ToUniversalTime() <= clock.AgoraUtc)
                throw new ValidacaoException("VISITA_INVALIDA", "novaData", "A nova data tem de ser futura.");
            missao.DataProposta = nova.ToUniversalTime();
            missao.EstadoVisita = EstadoVisita.Reagendada;
            resumo = $"Pedida outra data: {missao.DataProposta:yyyy-MM-ddTHH:mmZ}.";
        }
        else
        {
            if (motivo is null || motivo.Length < 5)
                throw new ValidacaoException("MOTIVO_OBRIGATORIO", "motivo", "Indique o motivo da recusa (5 a 500 caracteres) ou proponha outra data.");
            missao.EstadoVisita = EstadoVisita.Recusada;
            resumo = "Visita recusada.";
        }
        if (motivo is not null) missao.MotivoVisita = motivo;
        missao.UpdatedAt = clock.AgoraUtc;
        await auditoria.RegistarAsync(AccoesAuditoria.ResponderVisita, nameof(Missao), missao.Id, $"{resumo} Por {actor.Perfil}.", ct);
        if (avisos is not null)
        {
            var quando = $"{missao.DataProposta?.AddHours(1):dd/MM/yyyy HH:mm}"; // hora de Luanda
            var (titulo, texto) = missao.EstadoVisita switch
            {
                EstadoVisita.Confirmada => ("Visita confirmada", $"O agricultor confirmou a visita de {quando}."),
                EstadoVisita.Reagendada => ("Outra data pedida", $"O agricultor pediu a visita para {quando}. Confirme ou proponha outra."),
                _ => ("Visita recusada", $"Motivo: {motivo}. Proponha outra data.")
            };
            await avisos.AvisarAsync(missao, $"{titulo}: {missao.Referencia}", texto, ct);
        }
        await unitOfWork.SaveChangesAsync(ct);
        return await RespostaAsync(missao, ct);
    }

    public async Task<MissaoResponse> PrepararAsync(Guid id, PreparacaoVisitaRequest request, CancellationToken ct)
    {
        var missao = await DoInspectorAsync(id, ct);
        ExigirActiva(missao);
        var checklist = (request.Checklist ?? []).Select(x => x?.Trim() ?? "").Where(x => x.Length > 0).ToList();
        if (checklist.Count > 30 || checklist.Any(x => x.Length > 200))
            throw new ValidacaoException("PREPARACAO_INVALIDA", "checklist", "Até 30 itens, cada um com até 200 caracteres.");
        var notas = Cortar(request.Notas?.Trim(), 2000);
        missao.PreparacaoJson = JsonSerializer.Serialize(new { checklist, notas });
        missao.PreparacaoEm = clock.AgoraUtc;
        missao.UpdatedAt = clock.AgoraUtc;
        await auditoria.RegistarAsync(AccoesAuditoria.PrepararVisita, nameof(Missao), missao.Id, $"Preparação com {checklist.Count} itens.", ct);
        await unitOfWork.SaveChangesAsync(ct);
        return await missaoService.GetAsync(missao.Id, ct);
    }

    public async Task<CheckInResponse> CheckInAsync(Guid id, CheckInRequest request, CancellationToken ct)
    {
        var missao = await DoInspectorAsync(id, ct);
        ExigirActiva(missao);
        var erros = new Dictionary<string, string[]>();
        if (request.Latitude is not (>= -90 and <= 90)) erros["latitude"] = ["Latitude obrigatória, de -90 a 90."];
        if (request.Longitude is not (>= -180 and <= 180)) erros["longitude"] = ["Longitude obrigatória, de -180 a 180."];
        if (request.PrecisaoM is < 0 or > 100_000) erros["precisaoM"] = ["Precisão de 0 a 100000 m."];
        if (erros.Count > 0) throw new ValidacaoException("CHECKIN_INVALIDO", "Posição inválida.", erros);
        var (lat, lon) = (request.Latitude!.Value, request.Longitude!.Value);
        var parcela = await parcelas.GetByIdAsync(missao.ParcelaId, ct);
        var fazenda = parcela is null ? null : await fazendas.GetByIdAsync(parcela.FazendaId, ct);
        double? distancia = fazenda?.Localizacao is { Latitude: { } flat, Longitude: { } flon }
            ? Math.Round(RegrasPaineis.DistanciaMetros(lat, lon, flat, flon), 0) : null;
        var raio = _opcoes.RaioCheckInMetros;
        missao.CheckInEm = clock.AgoraUtc;
        missao.CheckInLatitude = lat;
        missao.CheckInLongitude = lon;
        missao.CheckInPrecisaoM = request.PrecisaoM;
        missao.CheckInDistanciaM = distancia;
        missao.CheckInForaDoRaio = distancia > raio;
        (missao.ImpedimentoTipo, missao.ImpedimentoDescricao, missao.ImpedimentoEm) = (null, null, null); // conseguiu entrar
        if (missao.Estado == EstadoMissao.Atribuida) // o check-in inicia a missão
        {
            missao.Estado = EstadoMissao.EmCurso;
            missao.IniciadaEm = clock.AgoraUtc;
        }
        missao.UpdatedAt = clock.AgoraUtc;
        await auditoria.RegistarAsync(AccoesAuditoria.CheckInVisita, nameof(Missao), missao.Id,
            $"Check-in a {(distancia is null ? "distância desconhecida" : $"{distancia:0} m")} (raio {raio} m){(missao.CheckInForaDoRaio == true ? ", fora do raio" : "")}.", ct);
        await unitOfWork.SaveChangesAsync(ct);
        return RegrasMissaoCampo.CheckIn(missao, raio)!;
    }

    public async Task<MissaoResponse> RegistarImpedimentoAsync(Guid id, ImpedimentoVisitaRequest request, CancellationToken ct)
    {
        var missao = await DoInspectorAsync(id, ct);
        ExigirActiva(missao);
        var descricao = request.Descricao?.Trim() ?? "";
        var erros = new Dictionary<string, string[]>();
        if (!Enum.IsDefined(request.Tipo)) erros["tipo"] = ["Indique o motivo do impedimento."];
        if (descricao.Length is < 5 or > 1000) erros["descricao"] = ["Descreva o impedimento (5 a 1000 caracteres)."];
        if (erros.Count > 0) throw new ValidacaoException("IMPEDIMENTO_INVALIDO", "Dados do impedimento inválidos.", erros);
        missao.ImpedimentoTipo = request.Tipo;
        missao.ImpedimentoDescricao = descricao;
        missao.ImpedimentoEm = clock.AgoraUtc;
        // A visita marcada não se fez: volta a precisar de data.
        missao.DataProposta = null;
        missao.EstadoVisita = null;
        missao.MotivoVisita = null;
        missao.UpdatedAt = clock.AgoraUtc;
        var tipo = request.Tipo.GetDescription();
        await auditoria.RegistarAsync(AccoesAuditoria.RegistarImpedimento, nameof(Missao), missao.Id, $"{tipo}: {Cortar(descricao, 300)}", ct);
        if (avisos is not null) await avisos.AvisarEquipaAsync(missao, $"Visita impedida: {missao.Referencia}", $"{tipo}. {descricao}", ct);
        if (await ContextoAsync(missao, ct) is { } c)
            await notificacoes.NotificarAgricultorAsync(c.Agricultor, null, TipoNotificacao.Visita, $"Visita por remarcar: {missao.Referencia}",
                $"A visita à parcela {c.Parcela} não se pôde fazer. O inspector vai propor outra data.", ct);
        await unitOfWork.SaveChangesAsync(ct);
        return await missaoService.GetAsync(missao.Id, ct);
    }

    public async Task<RelatorioMissaoV2Response> GuardarRelatorioAsync(Guid id, RelatorioMissaoV2Request request, CancellationToken ct)
    {
        var missao = await DoInspectorAsync(id, ct);
        if (missao.Estado == EstadoMissao.Cancelada)
            throw new ConflitoException(MissaoService.EstadoInvalido, "A missão foi cancelada.");
        if (RegrasMissaoCampo.RelatorioFechado(missao))
            throw new ConflitoException(RelatorioJaEnviado, "O relatório já foi enviado: só se altera se a revisão pedir complemento.");
        if (missao.Estado == EstadoMissao.Concluida && missao.EstadoRelatorio is null)
            throw new ConflitoException(RelatorioJaEnviado, "Esta missão foi concluída com o relatório antigo.");
        if (request.ExtensaoDanosPct is < 0 or > 100)
            throw new ValidacaoException("RELATORIO_INVALIDO", "extensaoDanosPct", "A extensão dos danos vai de 0 a 100 %.");
        var rascunho = await relatorios.RascunhoAsync(missao.Id, ct);
        if (rascunho is null)
        {
            rascunho = new RelatorioMissaoVersao { MissaoId = missao.Id, Versao = 0, CreatedAt = clock.AgoraUtc };
            await relatorios.AddAsync(rascunho, ct);
        }
        rascunho.FaseCultura = Cortar(request.FaseCultura?.Trim(), 100);
        rascunho.ExtensaoDanosPct = request.ExtensaoDanosPct;
        rascunho.CausaProvavel = Cortar(request.CausaProvavel?.Trim(), 500);
        rascunho.Observacoes = Cortar(request.Observacoes?.Trim(), 8000);
        rascunho.Recomendacao = Cortar(request.Recomendacao?.Trim(), 2000);
        rascunho.DadosConfirmados = missao.PropostaId is null ? null : request.DadosConfirmados;
        rascunho.UpdatedAt = clock.AgoraUtc;
        if (missao.EstadoRelatorio != EstadoRelatorioMissao.ComplementoPedido) missao.EstadoRelatorio = EstadoRelatorioMissao.Rascunho;
        missao.UpdatedAt = clock.AgoraUtc;
        await auditoria.RegistarAsync(AccoesAuditoria.GuardarRelatorio, nameof(Missao), missao.Id, "Rascunho do relatório guardado.", ct);
        await unitOfWork.SaveChangesAsync(ct);
        return await MontarAsync(missao, ct);
    }

    public async Task<RelatorioMissaoV2Response> EnviarRelatorioAsync(Guid id, CancellationToken ct)
    {
        var missao = await DoInspectorAsync(id, ct);
        if (RegrasMissaoCampo.RelatorioFechado(missao))
            throw new ConflitoException(RelatorioJaEnviado, "O relatório já foi enviado.");
        if (missao.Estado == EstadoMissao.Cancelada || (missao.Estado == EstadoMissao.Concluida && missao.EstadoRelatorio is null))
            throw new ConflitoException(MissaoService.EstadoInvalido, $"Uma missão {missao.Estado} não recebe este relatório.");
        // Validar uma proposta é presencial: sem chegada registada não há relatório.
        if (missao.PropostaId is not null && missao.Estado is EstadoMissao.Atribuida or EstadoMissao.EmCurso && !RegrasMissaoCampo.VisitaFeita(missao))
            throw new ConflitoException(VisitaPorFazer, "Registe primeiro a chegada à fazenda: os dados da proposta validam-se no local.");
        var rascunho = await relatorios.RascunhoAsync(missao.Id, ct);
        var erros = new Dictionary<string, string[]>();
        if (rascunho is null) erros["relatorio"] = ["Guarde primeiro o rascunho do relatório."];
        else
        {
            if ((rascunho.Observacoes?.Length ?? 0) < MissaoService.RelatorioMinimo)
                erros["observacoes"] = [$"As observações têm de ter pelo menos {MissaoService.RelatorioMinimo} caracteres."];
            var sinistro = missao.PropostaId is null; // a vistoria de uma proposta não tem danos nem causa
            if (sinistro && string.IsNullOrWhiteSpace(rascunho.CausaProvavel)) erros["causaProvavel"] = ["Indique a causa provável."];
            if (sinistro && rascunho.ExtensaoDanosPct is null) erros["extensaoDanosPct"] = ["Indique a extensão dos danos (0 a 100 %)."];
            if (!sinistro && rascunho.DadosConfirmados is null) erros["dadosConfirmados"] = ["Diga se os dados da proposta conferem com o que viu na fazenda."];
        }
        if (erros.Count > 0) throw new ValidacaoException(RelatorioIncompleto, "O relatório não está completo.", erros);

        var versoes = await relatorios.VersoesAsync(missao.Id, ct);
        var complementoAberto = (await relatorios.ComplementosAsync(missao.Id, ct)).LastOrDefault(c => !c.Aprovado && c.RespondidoEm is null);
        var versao = new RelatorioMissaoVersao
        {
            MissaoId = missao.Id, Versao = versoes.Count + 1, FaseCultura = rascunho!.FaseCultura, ExtensaoDanosPct = rascunho.ExtensaoDanosPct,
            CausaProvavel = rascunho.CausaProvavel, Observacoes = rascunho.Observacoes, Recomendacao = rascunho.Recomendacao,
            DadosConfirmados = rascunho.DadosConfirmados, EnviadoEm = clock.AgoraUtc, EnviadoPor = Cortar(actor.Nome, 150), ComplementoId = complementoAberto?.Id, CreatedAt = clock.AgoraUtc
        };
        await relatorios.AddAsync(versao, ct);
        if (complementoAberto is not null)
        {
            complementoAberto.RespondidoEm = clock.AgoraUtc;
            complementoAberto.VersaoResposta = versao.Versao;
        }
        missao.EstadoRelatorio = EstadoRelatorioMissao.Enviado;
        // Compatível com o fluxo antigo: o texto do relatório e a conclusão da missão.
        missao.Relatorio = missao.PropostaId is not null ? versao.Observacoes : $"Causa provável: {versao.CausaProvavel}. Extensão dos danos: {versao.ExtensaoDanosPct:0.#} %. {versao.Observacoes}";
        missao.RelatorioLatitude ??= missao.CheckInLatitude;
        missao.RelatorioLongitude ??= missao.CheckInLongitude;
        if (missao.Estado is EstadoMissao.Atribuida or EstadoMissao.EmCurso)
        {
            missao.IniciadaEm ??= clock.AgoraUtc;
            missao.Estado = EstadoMissao.Concluida;
            missao.ConcluidaEm = clock.AgoraUtc;
        }
        missao.UpdatedAt = clock.AgoraUtc;
        await auditoria.RegistarAsync(AccoesAuditoria.EnviarRelatorioV2, nameof(Missao), missao.Id,
            $"Relatório v{versao.Versao} enviado{(complementoAberto is null ? "" : " (resposta a complemento)")}{versao.DadosConfirmados switch { true => ", dados validados", false => ", dados não conferem", _ => "" }}.", ct);
        if (versao.DadosConfirmados is { } conferem)
        {
            if (conferem) // a validação do Inspector liberta o pagamento do prémio
            {
                missao.EstadoRelatorio = EstadoRelatorioMissao.Aprovado;
                missao.RelatorioAprovadoEm = clock.AgoraUtc;
                missao.RelatorioAprovadoPor = Cortar(actor.Nome, 150);
                if (vistorias is not null) await vistorias.AposAprovacaoAsync(missao, ct);
            }
            if (avisos is not null)
                await avisos.AvisarEquipaAsync(missao, conferem ? $"Dados validados: {missao.Referencia}" : $"Dados não conferem: {missao.Referencia}",
                    conferem ? "O inspector validou os dados na fazenda. O agricultor já pode pagar o prémio."
                        : $"O inspector não validou os dados. Peça um complemento ou recuse a proposta. {versao.Observacoes}", ct);
        }
        await unitOfWork.SaveChangesAsync(ct);
        return await MontarAsync(missao, ct);
    }

    public async Task<RelatorioMissaoV2Response> RelatorioAsync(Guid id, CancellationToken ct)
    {
        _ = await missaoService.GetAsync(id, ct); // 404 a outro inspector e ao agricultor
        var missao = await missoes.GetByIdAsync(id, ct) ?? throw new NotFoundException("Missão não encontrada.");
        return await MontarAsync(missao, ct);
    }

    public async Task<RelatorioMissaoV2Response> ReverRelatorioAsync(Guid id, RevisaoRelatorioRequest request, CancellationToken ct)
    {
        Permissoes.ExigirFuncionario(actor, "rever relatórios");
        var aprovar = string.Equals(request.Decisao, "Aprovar", StringComparison.OrdinalIgnoreCase);
        var complemento = string.Equals(request.Decisao, "PedirComplemento", StringComparison.OrdinalIgnoreCase);
        if (!aprovar && !complemento)
            throw new ValidacaoException("DECISAO_INVALIDA", "decisao", "A decisão é Aprovar ou PedirComplemento.");
        var texto = request.Texto?.Trim() ?? "";
        if (complemento && texto.Length is < 5 or > 2000)
            throw new ValidacaoException("MOTIVO_OBRIGATORIO", "texto", "Diga o que falta no relatório (5 a 2000 caracteres).");
        var missao = await missoes.GetByIdAsync(id, ct) ?? throw new NotFoundException("Missão não encontrada.");
        if (missao.EstadoRelatorio != EstadoRelatorioMissao.Enviado)
            throw new ConflitoException(MissaoService.EstadoInvalido, "Só um relatório enviado (e ainda não revisto) se revê.");
        var versoes = await relatorios.VersoesAsync(missao.Id, ct);
        if (aprovar && versoes.LastOrDefault()?.DadosConfirmados == false)
            throw new ConflitoException(DadosNaoConfirmados, "O inspector não validou os dados. Peça um complemento ou recuse a proposta.");
        await relatorios.AddComplementoAsync(new ComplementoMissao
        {
            MissaoId = missao.Id, VersaoRevista = versoes.Count, Aprovado = aprovar, Texto = Cortar(texto, 2000) ?? "",
            RevistoPor = Cortar(actor.Nome, 150) ?? "", RevistoEm = clock.AgoraUtc, CreatedAt = clock.AgoraUtc
        }, ct);
        missao.EstadoRelatorio = aprovar ? EstadoRelatorioMissao.Aprovado : EstadoRelatorioMissao.ComplementoPedido;
        if (aprovar)
        {
            missao.RelatorioAprovadoEm = clock.AgoraUtc;
            missao.RelatorioAprovadoPor = Cortar(actor.Nome, 150);
            if (vistorias is not null) await vistorias.AposAprovacaoAsync(missao, ct);
        }
        missao.UpdatedAt = clock.AgoraUtc;
        await auditoria.RegistarAsync(AccoesAuditoria.ReverRelatorio, nameof(Missao), missao.Id,
            aprovar ? $"Relatório v{versoes.Count} aprovado." : $"Complemento pedido ao relatório v{versoes.Count}: {Cortar(texto, 300)}", ct);
        if (avisos is not null)
            await avisos.AvisarAsync(missao, aprovar ? $"Relatório aprovado: {missao.Referencia}" : $"Complemento pedido: {missao.Referencia}",
                aprovar ? $"A versão {versoes.Count} foi aprovada pela NOSSA." : texto, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return await MontarAsync(missao, ct);
    }

    public async Task<ContactoMissaoResponse> ContactoAsync(Guid id, CancellationToken ct)
    {
        var missao = await DoInspectorAsync(id, ct);
        if (missao.Estado is not (EstadoMissao.Atribuida or EstadoMissao.EmCurso))
            throw new AccaoNaoPermitidaException("O contacto só está disponível enquanto a missão está atribuída ou em curso.", ContactoIndisponivel);
        var ctx = await ContextoAsync(missao, ct) ?? throw new NotFoundException("Missão não encontrada.");
        var agricultor = await agricultores.GetByIdAsync(ctx.Agricultor, ct) ?? throw new NotFoundException("Missão não encontrada.");
        await auditoria.RegistarAsync(AccoesAuditoria.RevelarContacto, EntidadesAuditoria.Agricultor, agricultor.Id,
            $"Telefone revelado ao inspector da missão {missao.Referencia ?? missao.Id.ToString()}.", ct);
        await unitOfWork.SaveChangesAsync(ct);
        return new ContactoMissaoResponse(missao.Id, agricultor.Nome, agricultor.Telefone,
            "Use este contacto só para combinar a visita. Este acesso fica registado.");
    }

    public async Task<SincronizacaoEstadoResponse> SincronizacaoAsync(CancellationToken ct)
    {
        if (actor.Perfil != PerfilActor.Inspector || !Guid.TryParse(actor.Sub, out var inspectorId))
            throw new AccaoNaoPermitidaException("Só o Inspector sincroniza o trabalho de campo.");
        var lista = await missoes.ListAsync(inspectorId, null, null, null, 500, ct);
        var activas = lista.Count(m => m.Estado is EstadoMissao.Atribuida or EstadoMissao.EmCurso);
        var rascunhos = lista.Count(m => m.EstadoRelatorio is EstadoRelatorioMissao.Rascunho or EstadoRelatorioMissao.ComplementoPedido);
        var (total, concluidas, ultima) = await idempotencia.ResumoAsync(ct);
        var recentes = new List<RelatorioRecebidoResponse>();
        foreach (var m in lista.Where(RegrasMissaoCampo.RelatorioFechado).OrderByDescending(m => m.UpdatedAt).Take(5))
            if ((await relatorios.VersoesAsync(m.Id, ct)).LastOrDefault() is { } v)
                recentes.Add(new RelatorioRecebidoResponse(m.Id, m.Referencia, v.Versao, v.EnviadoEm));
        return new SincronizacaoEstadoResponse(clock.AgoraUtc, activas, rascunhos, total, concluidas, ultima, _opcoes.IdempotenciaDias,
            _opcoes.AnexoMaxBytes, _opcoes.AnexosMaxPorRecurso, TiposAnexo) { Recentes = recentes };
    }

    private async Task<RelatorioMissaoV2Response> MontarAsync(Missao missao, CancellationToken ct)
    {
        var dono = actor.Perfil == PerfilActor.Inspector && Guid.TryParse(actor.Sub, out var s) && s == missao.InspectorId;
        var rascunho = dono ? await relatorios.RascunhoAsync(missao.Id, ct) : null;
        var versoes = await relatorios.VersoesAsync(missao.Id, ct);
        var complementos = await relatorios.ComplementosAsync(missao.Id, ct);
        return new RelatorioMissaoV2Response(missao.Id, missao.Referencia, missao.EstadoRelatorio, missao.EstadoRelatorio?.GetDescription(),
            rascunho is null ? null : Versao(rascunho), versoes.Select(Versao).ToList(),
            complementos.Select(c => new ComplementoMissaoResponse(c.Id, c.VersaoRevista, c.Aprovado, c.Texto, c.RevistoPor, c.RevistoEm,
                c.RespondidoEm, c.VersaoResposta)).ToList(), missao.RelatorioAprovadoEm, missao.RelatorioAprovadoPor);
    }

    private static RelatorioVersaoResponse Versao(RelatorioMissaoVersao v) => new(v.Id, v.Versao, v.FaseCultura, v.ExtensaoDanosPct,
        v.CausaProvavel, v.Observacoes, v.Recomendacao, v.EnviadoEm, v.EnviadoPor, v.ComplementoId, v.UpdatedAt ?? v.CreatedAt, v.DadosConfirmados);

    /// <summary>A missão do Inspector autenticado; a de outro (ou outro perfil) dá 404.</summary>
    private async Task<Missao> DoInspectorAsync(Guid id, CancellationToken ct)
    {
        var missao = await missoes.GetByIdAsync(id, ct);
        if (missao is null || actor.Perfil != PerfilActor.Inspector || !Guid.TryParse(actor.Sub, out var sub) || sub != missao.InspectorId)
            throw new NotFoundException("Missão não encontrada.");
        return missao;
    }

    private static void ExigirActiva(Missao m)
    {
        if (m.Estado is not (EstadoMissao.Atribuida or EstadoMissao.EmCurso))
            throw new ConflitoException(MissaoService.EstadoInvalido, $"Uma missão {m.Estado} já não recebe esta acção.");
    }

    private async Task<(Guid Agricultor, string Parcela)?> ContextoAsync(Missao m, CancellationToken ct)
    {
        var parcela = await parcelas.GetByIdAsync(m.ParcelaId, ct);
        if (parcela is null || await fazendas.GetByIdAsync(parcela.FazendaId, ct) is not { } fazenda) return null;
        return (fazenda.AgricultorId, parcela.Nome);
    }

    /// <summary>O agricultor não chega a GET /missoes: devolve-lhe só o essencial da visita (sem dados do inspector além do nome).</summary>
    private async Task<MissaoResponse> RespostaAsync(Missao missao, CancellationToken ct)
    {
        if (actor.Perfil != PerfilActor.Agricultor) return await missaoService.GetAsync(missao.Id, ct);
        return new MissaoResponse(missao.Id, missao.Tipo, missao.Estado, missao.ParcelaId, null, Guid.Empty, null, null, missao.DataLimite,
            "", null, null, null, null, missao.CreatedAt, missao.IniciadaEm, missao.ConcluidaEm, null, [])
        {
            Referencia = missao.Referencia, DataProposta = missao.DataProposta, EstadoVisita = missao.EstadoVisita, MotivoVisita = missao.MotivoVisita
        };
    }

    private static string? Cortar(string? s, int max) => string.IsNullOrEmpty(s) ? null : s.Length > max ? s[..max] : s;
}
