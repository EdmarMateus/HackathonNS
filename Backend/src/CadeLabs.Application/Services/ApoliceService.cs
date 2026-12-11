using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Interfaces;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Interfaces;

namespace CadeLabs.Application.Services;

public class ApoliceService(
    IApoliceRepository repository,
    IParcelaRepository parcelaRepository,
    IFazendaRepository fazendaRepository,
    INotificacaoRepository notificacaoRepository,
    ICotacaoService cotacaoService,
    IUnitOfWork unitOfWork) : IApoliceService
{
    public async Task<ApoliceResponse> CreateAsync(CreateApoliceRequest request, CancellationToken ct)
    {
        var cotacao = await cotacaoService.CreateAsync(
            new CreateCotacaoRequest(request.ParcelaId, request.DataSementeira, request.Capital), ct);

        var apolice = new Apolice
        {
            Numero = GerarNumero(),
            ParcelaId = cotacao.ParcelaId,
            ProdutoId = cotacao.Produto?.Id,
            EstacaoId = cotacao.Estacao?.Id,
            Capital = cotacao.Capital,
            DataSementeira = cotacao.DataSementeira,
            DataAdesao = DateTime.UtcNow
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
            await NotificarAsync(apolice, TipoNotificacao.ApoliceRecusada, "Pedido de seguro recusado",
                $"Não foi possível aceitar o pedido {apolice.Numero}. {apolice.MotivoRecusa}", ct);

        await unitOfWork.SaveChangesAsync(ct);
        return ToResponse(apolice);
    }

    public async Task<ApoliceResponse> PagarSimuladoAsync(Guid id, CancellationToken ct)
    {
        var apolice = await repository.GetByIdAsync(id, ct)
            ?? throw new NotFoundException("Apólice não encontrada.");

        if (apolice.Estado != EstadoApolice.AguardaPagamento)
            throw new DomainException(
                $"Só é possível pagar uma apólice a aguardar pagamento. Estado actual: {apolice.Estado.GetDescription()}.");

        apolice.Estado = EstadoApolice.Activa;
        apolice.DataActivacao = DateTime.UtcNow;

        await NotificarAsync(apolice, TipoNotificacao.ApoliceActiva, "Apólice activa",
            $"A sua apólice {apolice.Numero} está activa. Pagou {apolice.PremioTotal.ToValor()} AOA e o valor seguro é " +
            $"{apolice.Capital.ToValor()} AOA. A partir de agora acompanhamos a chuva por si.", ct);

        await unitOfWork.SaveChangesAsync(ct);
        return ToResponse(apolice);
    }

    public async Task<ApoliceResponse> GetByIdAsync(Guid id, CancellationToken ct)
    {
        var apolice = await repository.GetByIdAsync(id, ct)
            ?? throw new NotFoundException("Apólice não encontrada.");
        return ToResponse(apolice);
    }

    public async Task<IReadOnlyList<ApoliceResponse>> ListAsync(Guid? agricultorId, CancellationToken ct) =>
        (await repository.ListAsync(agricultorId, ct)).Select(ToResponse).ToList();

    private async Task NotificarAsync(Apolice apolice, TipoNotificacao tipo, string titulo, string mensagem, CancellationToken ct)
    {
        var parcela = await parcelaRepository.GetByIdAsync(apolice.ParcelaId, ct)
            ?? throw new NotFoundException("Parcela não encontrada.");
        var fazenda = await fazendaRepository.GetByIdAsync(parcela.FazendaId, ct)
            ?? throw new NotFoundException("Fazenda não encontrada.");

        await notificacaoRepository.AddAsync(new Notificacao
        {
            AgricultorId = fazenda.AgricultorId,
            ApoliceId = apolice.Id,
            Tipo = tipo,
            Titulo = titulo,
            Mensagem = mensagem
        }, ct);
    }

    private static string GerarNumero() =>
        $"NS-{DateTime.UtcNow:yyyy}-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}";

    private static ApoliceResponse ToResponse(Apolice a) =>
        new(a.Id, a.Numero, a.ParcelaId, a.ProdutoId, a.EstacaoId, a.Capital, a.DataSementeira,
            a.Estado, a.Estado.GetDescription(), a.MotivoRecusa,
            a.PremioPuro, a.Margem, a.Imposto, a.PremioTotal, a.DataAdesao, a.DataActivacao);
}
