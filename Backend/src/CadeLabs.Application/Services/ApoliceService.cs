using CadeLabs.Application.Seguranca;
using CadeLabs.Application.Auditoria;
using CadeLabs.Application.DTOs.Request;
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

public class ApoliceService(
    IApoliceRepository repository,
    IProdutoSeguroRepository produtoRepository,
    IEstacaoMeteorologicaRepository estacaoRepository,
    IIndemnizacaoRepository indemnizacaoRepository,
    IIndemnizacaoService indemnizacaoService,
    INotificacaoService notificacaoService,
    IAuditoriaService auditoria,
    ICotacaoService cotacaoService,
    IFonteChuvaService fonteChuvaService,
    IClock clock,
    IUnitOfWork unitOfWork,
    IAcessoDadosService acesso,
    IParametroActuarialService? parametrosActuariais = null,
    IAccoesDisponiveis? accoes = null) : IApoliceService
{
    public async Task<ApoliceResponse> CreateAsync(CreateApoliceRequest request, CancellationToken ct)
    {
        var interna = await cotacaoService.CotarAsync(
            new CreateCotacaoRequest(request.ParcelaId, request.DataSementeira, request.Capital, request.ParcelaCulturaId, request.Cultura), ct);
        var cotacao = interna.Resposta;

        // A célula da grelha só passa a existir na BD quando alguém contrata (a cotação não grava nada).
        var fonte = interna.Fonte is not null && cotacao.Elegivel ? await fonteChuvaService.GarantirAsync(interna.Fonte, ct) : null;

        var apolice = new Apolice
        {
            Numero = NumeroApolice.Gerar(clock),
            ParcelaId = cotacao.ParcelaId,
            ProdutoId = cotacao.Produto?.Id,
            EstacaoId = fonte?.Id ?? cotacao.Estacao?.Id,
            ParcelaCulturaId = interna.Cultura.ParcelaCulturaId,
            Cultura = interna.Cultura.Cultura,
            FonteTipo = interna.Fonte?.Tipo,
            DistanciaFonteKm = interna.Fonte?.DistanciaKm,
            LocalizacaoAproximada = interna.Fonte?.LocalizacaoAproximada ?? false,
            RegiaoCodigo = interna.Fonte?.RegiaoCodigo,
            Capital = cotacao.Capital,
            DataSementeira = cotacao.DataSementeira,
            DataAdesao = clock.AgoraUtc
        };

        if (cotacao.Elegivel)
        {
            apolice.Estado = EstadoApolice.AguardaPagamento;
            apolice.PremioPuro = cotacao.Premio!.Puro;
            apolice.Margem = cotacao.Premio.Margem;
            apolice.Imposto = cotacao.Premio.Imposto;
            apolice.PremioTotal = cotacao.Premio.Total;
        }
        else
        {
            apolice.Estado = EstadoApolice.Recusada;
            apolice.MotivoRecusa = string.Join(" ", cotacao.MotivosRecusa);
        }

        await repository.AddAsync(apolice, ct);
        if (apolice.Estado != EstadoApolice.Recusada)
            await FotografarRegrasAsync(apolice, interna.Produto, ct);

        if (apolice.Estado == EstadoApolice.Recusada)
            await notificacaoService.NotificarAsync(apolice, TipoNotificacao.ApoliceRecusada, "Pedido de seguro recusado",
                $"Não foi possível aceitar o pedido {apolice.Numero}. {apolice.MotivoRecusa}", ct);

        await auditoria.RegistarAsync(
            apolice.Estado == EstadoApolice.Recusada ? AccoesAuditoria.RecusarApolice : AccoesAuditoria.CriarApolice,
            EntidadesAuditoria.Apolice, apolice.Id,
            apolice.Estado == EstadoApolice.Recusada
                ? $"Pedido {apolice.Numero} recusado: {apolice.MotivoRecusa}"
                : $"Apólice {apolice.Numero} criada: {interna.Cultura.Cultura.GetDescription()} ({interna.Cultura.PercentagemArea:0.##}% da parcela, " +
                  $"{cotacao.AreaSeguradaHa.ToArea()} ha), capital {apolice.Capital.ToValor()} AOA, prémio {apolice.PremioTotal.ToValor()} AOA. " +
                  $"Fonte de chuva: {(interna.Fonte is null ? "—" : $"{FonteChuvaMapper.Codigo(interna.Fonte.Tipo)} {interna.Fonte.Descricao()}")}.", ct);

        await unitOfWork.SaveChangesAsync(ct);
        return ApoliceMapper.ToResponse(apolice, clock);
    }

    /// <summary>Guarda no SnapshotRegras as versões dos parâmetros do prémio e liga-as à apólice (LigacaoParametro).</summary>
    internal async Task FotografarRegrasAsync(Apolice apolice, ProdutoSeguro? produto, CancellationToken ct)
    {
        if (parametrosActuariais is null) return;
        var usados = await parametrosActuariais.EmVigorAsync(Parametros.CodigosParametros.Premio, ct);
        apolice.SnapshotRegrasJson = Parametros.SnapshotRegras.Criar(produto, usados, clock.AgoraUtc).ToJson();
        await parametrosActuariais.RegistarUsoAsync(TipoEntidadeParametro.Apolice, apolice.Id, usados, null, ct);
    }

    public async Task<ApoliceResponse> PagarSimuladoAsync(Guid id, CancellationToken ct)
    {
        var apolice = await repository.GetByIdAsync(id, ct)
            ?? throw new NotFoundException("Apólice não encontrada.");

        if (apolice.Estado != EstadoApolice.AguardaPagamento)
            throw new DomainException(
                $"Só é possível pagar uma apólice a aguardar pagamento. Estado actual: {apolice.Estado.GetDescription()}.");

        var produto = await produtoRepository.GetByIdAsync(apolice.ProdutoId!.Value, ct)
            ?? throw new NotFoundException("Produto não encontrado.");
        var estacao = await estacaoRepository.GetByIdAsync(apolice.EstacaoId!.Value, ct)
            ?? throw new NotFoundException("Estação não encontrada.");

        apolice.Estado = EstadoApolice.Activa;
        apolice.DataActivacao = clock.AgoraUtc;
        await auditoria.RegistarAsync(AccoesAuditoria.PagarPremioSimulado, EntidadesAuditoria.Apolice, apolice.Id,
            $"Prémio de {apolice.PremioTotal.ToValor()} AOA pago (simulação). Apólice {apolice.Numero} activa.", ct);

        await notificacaoService.NotificarAsync(apolice, TipoNotificacao.ApoliceActiva,
            MensagensNotificacao.TituloApoliceActiva, MensagensNotificacao.ApoliceActiva(apolice, produto, estacao), ct);

        await unitOfWork.SaveChangesAsync(ct);
        return ApoliceMapper.ToResponse(apolice, clock);
    }

    /// <summary>Atalho por apólice para POST /indemnizacoes/{id}/confirmar-pagamento-simulado (mesmas regras: só de Autorizada).</summary>
    public async Task<IndemnizacaoResponse> PagarIndemnizacaoSimuladaAsync(Guid id, CancellationToken ct)
    {
        var apolice = await repository.GetByIdAsync(id, ct)
            ?? throw new NotFoundException("Apólice não encontrada.");
        var indemnizacao = await indemnizacaoRepository.GetByApoliceAsync(apolice.Id, ct)
            ?? throw new DomainException("Esta apólice ainda não tem decisão de indemnização.");
        await indemnizacaoService.ConfirmarPagamentoSimuladoAsync(indemnizacao.Id, ct);
        return IndemnizacaoService.ToResponse((await indemnizacaoRepository.GetByApoliceAsync(apolice.Id, ct))!);
    }

    public async Task<ApoliceResponse> GetByIdAsync(Guid id, CancellationToken ct)
    {
        await acesso.ExigirAsync(RecursoProtegido.Apolice, id, ct);
        var apolice = await repository.GetByIdAsync(id, ct)
            ?? throw new NotFoundException("Apólice não encontrada.");
        return ComAccoes(ApoliceMapper.ToResponse(apolice, clock));
    }

    public async Task<IReadOnlyList<ApoliceResponse>> ListAsync(Guid? agricultorId, CancellationToken ct) =>
        (await repository.ListAsync(agricultorId, ct)).Select(a => ComAccoes(ApoliceMapper.ToResponse(a, clock))).ToList();

    private ApoliceResponse ComAccoes(ApoliceResponse r) => r with { ProximasAccoes = accoes?.DaApolice(r.Id, r.Estado) ?? [] };
}
