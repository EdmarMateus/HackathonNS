using CadeLabs.Application.Auditoria;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Models;
using CadeLabs.Application.Services;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;

namespace CadeLabs.Application.Demo;

/// <summary>Cenários do fluxo novo (T6): proposta → aceitar → pagar → emitir → evento de sinistro.</summary>
public enum CenarioFluxo
{
    /// <summary>Chuva a 40 % da normal (72 de 180 mm) → nível 2 com os níveis do seed → aprovado automaticamente e pago (simulação).</summary>
    Seca = 1,
    /// <summary>Produto de excesso de chuva (milho, Huíla, 2026/2027); chuva a 145 % da normal, entre o gatilho (130 %) e a saída (160 %)
    /// do seed → 50 % do capital → aprovado automaticamente e pago (simulação).</summary>
    ExcessoChuva = 2,
    /// <summary>Fonte decisora 72 mm e confirmação 110 mm → fontes divergentes → EmRevisao (decide o Operador).</summary>
    Divergencia = 3,
    /// <summary>Fecho dos dados (D11 c): chuva a 94 % da normal (170 de 180 mm) → nenhum nível atingido → sem indemnização.</summary>
    SemActivacao = 4,
    /// <summary>Fecho dos dados (D11 c): o mesmo evento pedido duas vezes → a segunda devolve o primeiro (Duplicado), nada se paga duas vezes.</summary>
    EventoDuplicado = 5,
    /// <summary>Fecho dos dados (D11 c): a fonte decisora está Crítica (sem dados há 12 dias) → evento Suspenso, sem ordem de pagamento.</summary>
    FalhaDeDados = 6
}

public interface IDemoFluxoService
{
    Task<DemoFluxoResponse> CorrerAsync(CenarioFluxo cenario, CancellationToken ct);
}

/// <summary>
/// Corre o fluxo de ponta a ponta com os serviços reais e um agricultor "[DEMO] … · Fluxo …" na Huíla.
/// A janela do evento é a dos 25 dias que acabaram ontem (fechada), com chuva e normal ilustrativas (normal 180 mm), enviadas no
/// pedido: o evento fica marcado "manual". Sem elas, POST /eventos/gerar lê as pêntadas (que a demonstração não tem).
/// </summary>
public class DemoFluxoService(
    IDadosReferenciaSeeder seeder,
    IProdutoSeguroRepository produtos,
    IDemoRepository demoRepository,
    IAgricultorService agricultorService,
    IFazendaService fazendaService,
    IParcelaService parcelaService,
    IPropostaService propostas,
    IEventoSinistroService eventos,
    IAuditoriaService auditoria,
    IUnitOfWork unitOfWork,
    IClock clock,
    IAgenteSistema? agente = null,
    ICasoRegisto? casoRegisto = null,
    IUtilizadorRepository? utilizadores = null,
    IMissaoRepository? missoes = null) : IDemoFluxoService
{
    private const decimal NormalMm = 180m;

    public async Task<DemoFluxoResponse> CorrerAsync(CenarioFluxo cenario, CancellationToken ct)
    {
        // A7: o que a demonstração cria fica em nome do agente Sistema (isento da separação de funções).
        using var _ = agente?.Activar();
        await seeder.SeedAsync(ct);
        var email = $"demo.fluxo-{cenario.ToString().ToLowerInvariant()}@cadelabs.ao";
        await demoRepository.RemoverAgricultoresDemoAsync([email], ct);

        var nif = $"DEMOF{(int)cenario:000}";
        var agricultor = await agricultorService.CreateAsync(new CreateAgricultorRequest($"[DEMO] Fluxo {cenario}", email, nif, $"92300010{(int)cenario}"), ct);
        var fazenda = await fazendaService.CreateAsync(new CreateFazendaRequest(agricultor.Id, $"Lavra Fluxo {cenario}", 5m,
            new LocalizacaoRequest(Provincia.Huila, "Lubango", null, "Lavra de demonstração", -14.95, 13.55, 15, OrigemCoordenadas.Gps)), ct);
        var parcela = await parcelaService.CreateAsync(new CreateParcelaRequest(fazenda.Id, "Parcela de milho", Cultura.Milho, 2m), ct);

        var hoje = clock.Hoje;
        Guid? produtoId = null;
        if (cenario == CenarioFluxo.ExcessoChuva)
            produtoId = (await produtos.ListAsync(ct)).FirstOrDefault(p => p.Activo && p.Nome == DadosReferencia.NomeProdutoExcessoMilho)?.Id
                ?? throw new NotFoundException("Produto de excesso de chuva do seed não encontrado.");
        var proposta = await propostas.CreateAsync(new CreatePropostaRequest(parcela.Id, hoje.AddDays(-1), null, ProdutoId: produtoId), ct);
        await propostas.AceitarAsync(proposta.Id, new AceitarPropostaRequest(true), ct);
        var pagamento = await propostas.PedirPagamentoAsync(proposta.Id, ct);
        await propostas.SimularConfirmacaoAsync(pagamento.Id, ct);
        var apolice = await propostas.EmitirAsync(proposta.Id, ct);

        var (chuva, confirmacao) = cenario switch
        {
            CenarioFluxo.Seca => (72m, (decimal?)null),
            CenarioFluxo.ExcessoChuva => (261m, null),
            CenarioFluxo.SemActivacao => (170m, null),
            CenarioFluxo.EventoDuplicado or CenarioFluxo.FalhaDeDados => (72m, null),
            _ => (72m, 110m)
        };
        var pedido = new GerarEventoRequest(apolice.Id, hoje.AddDays(-25), hoje.AddDays(-1), chuva, NormalMm,
            CadeLabs.Domain.Catalogos.CatalogoFontes.Simulada, ChuvaConfirmacaoMm: confirmacao, FonteVersao: "demo", MedidoEm: hoje.AddDays(-1),
            MotivoSuspensao: cenario == CenarioFluxo.FalhaDeDados
                ? "FONTE_CRITICA: demonstração — a fonte decisora não envia dados há 12 dias (acima de DADOS_ATRASO_MAX_DIAS); não se paga sem dados mínimos."
                : null);
        var evento = await eventos.GerarAsync(pedido, ct);
        if (cenario == CenarioFluxo.EventoDuplicado)
            evento = await eventos.GerarAsync(pedido, ct); // a segunda chegada do mesmo evento: devolve o primeiro, marcado Duplicado
        if (cenario is CenarioFluxo.Seca or CenarioFluxo.ExcessoChuva && evento.Estado == EstadoEventoSinistro.Aprovado)
        {
            await eventos.PagarSimuladoAsync(evento.Id, ct);
            evento = await eventos.ConfirmarPagamentoSimuladoAsync(evento.Id, ct);
        }

        if (cenario == CenarioFluxo.Divergencia)
            await CasoEMissaoAsync(agricultor.Id, apolice, evento, ct);

        var mensagem = $"Cenário {cenario}: apólice {apolice.Numero} emitida; evento {evento.EstadoNome}" +
                       $"{(evento.Nivel is null ? "" : $" (nível {evento.Nivel})")}{(evento.Duplicado ? "; pedido repetido: devolvido o evento existente (Duplicado)" : "")}.";
        await auditoria.RegistarAsync(AccoesAuditoria.CenarioDemo, EntidadesAuditoria.Demo, null, mensagem, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return new DemoFluxoResponse(cenario.ToString(), await propostas.GetAsync(proposta.Id, ct), apolice, evento, mensagem);
    }

    /// <summary>
    /// Painéis: a divergência abre um caso por triar (prioridade Alta, prazo pela regra) e, se houver um Inspector activo, uma missão de
    /// verificação ligada ao caso e ao evento (Atribuida, com os passos por fazer). Sem Inspector, só o caso.
    /// </summary>
    private async Task CasoEMissaoAsync(Guid agricultorId, ApoliceResponse apolice, EventoSinistroResponse evento, CancellationToken ct)
    {
        if (casoRegisto is null) return;
        var caso = await casoRegisto.AbrirAsync(agricultorId, apolice.Id, TipoCaso.Outro, PrioridadeCaso.Alta, OrigemCaso.Sistema,
            $"Fontes divergentes no evento {evento.Referencia}",
            "A fonte decisora e a de confirmação não concordam sobre a chuva da janela: é preciso confirmar no campo antes de decidir.",
            "Sistema", PerfilActor.Sistema, ct);
        caso.AssuntoCodigo = AssuntoCaso.Seca.ToString();
        caso.SubmetidoEm = clock.AgoraUtc;
        caso.PrazoResposta = CasoFluxoService.Prazo(clock.AgoraUtc, caso.Prioridade);
        if (utilizadores is null || missoes is null) return;
        var inspector = (await utilizadores.ListAsync(PerfilUtilizador.Inspector, EstadoUtilizador.Activo, null, 0, 1, ct)).Itens.FirstOrDefault();
        if (inspector is null) return;
        await missoes.AddAsync(new Domain.Entities.Missao
        {
            Tipo = TipoMissao.VerificacaoDeEvento, ParcelaId = apolice.ParcelaId, EventoSinistroId = evento.Id, InspectorId = inspector.Id,
            CasoId = caso.Id, DataLimite = clock.Hoje.AddDays(7), Objectivo = "Confirmar no campo o estado da cultura e a chuva da janela.",
            Instrucoes = $"Processo {caso.Numero}: fontes divergentes no evento {evento.Referencia}.", CreatedAt = clock.AgoraUtc
        }, ct);
    }
}
