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
    IClock clock,
    IUnitOfWork unitOfWork) : IApoliceService
{
    public async Task<ApoliceResponse> CreateAsync(CreateApoliceRequest request, CancellationToken ct)
    {
        var cotacao = await cotacaoService.CreateAsync(
            new CreateCotacaoRequest(request.ParcelaId, request.DataSementeira, request.Capital), ct);

        var apolice = new Apolice
        {
            Numero = NumeroApolice.Gerar(clock),
            ParcelaId = cotacao.ParcelaId,
            ProdutoId = cotacao.Produto?.Id,
            EstacaoId = cotacao.Estacao?.Id,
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

        if (apolice.Estado == EstadoApolice.Recusada)
            await notificacaoService.NotificarAsync(apolice, TipoNotificacao.ApoliceRecusada, "Pedido de seguro recusado",
                $"Não foi possível aceitar o pedido {apolice.Numero}. {apolice.MotivoRecusa}", ct);

        await auditoria.RegistarAsync(
            apolice.Estado == EstadoApolice.Recusada ? AccoesAuditoria.RecusarApolice : AccoesAuditoria.CriarApolice,
            EntidadesAuditoria.Apolice, apolice.Id,
            apolice.Estado == EstadoApolice.Recusada
                ? $"Pedido {apolice.Numero} recusado: {apolice.MotivoRecusa}"
                : $"Apólice {apolice.Numero} criada: capital {apolice.Capital.ToValor()} AOA, prémio {apolice.PremioTotal.ToValor()} AOA.", ct);

        await unitOfWork.SaveChangesAsync(ct);
        return ApoliceMapper.ToResponse(apolice, clock);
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
        var apolice = await repository.GetByIdAsync(id, ct)
            ?? throw new NotFoundException("Apólice não encontrada.");
        return ApoliceMapper.ToResponse(apolice, clock);
    }

    public async Task<IReadOnlyList<ApoliceResponse>> ListAsync(Guid? agricultorId, CancellationToken ct) =>
        (await repository.ListAsync(agricultorId, ct)).Select(a => ApoliceMapper.ToResponse(a, clock)).ToList();
}
