using CadeLabs.Application.Dtos.Requests;
using CadeLabs.Application.Dtos.Responses;
using CadeLabs.Application.Exceptions;
using CadeLabs.Application.Interfaces;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Exceptions;
using CadeLabs.Domain.Services;

namespace CadeLabs.Application.Services;

public sealed class AgricultorService(IAgricultorRepository repositorio, AgricultorDomainService servicoDeDominio) : IAgricultorService
{
    public async Task<AgricultorResposta> CriarAsync(CriarAgricultorPedido pedido, CancellationToken cancellationToken)
    {
        try
        {
            var agricultor = servicoDeDominio.Criar(pedido.Nome, pedido.Telefone, pedido.Email);
            await repositorio.AdicionarAsync(agricultor, cancellationToken);
            return Mapear(agricultor);
        }
        catch (ViolacaoDeInvarianteException exception)
        {
            throw new RegraDeNegocioException(exception.Message);
        }
    }

    public async Task<AgricultorResposta?> ObterAsync(Guid id, CancellationToken cancellationToken)
    {
        var agricultor = await repositorio.ObterAsync(id, cancellationToken);
        return agricultor is null ? null : Mapear(agricultor);
    }

    public async Task<IReadOnlyList<AgricultorResposta>> ListarAsync(int deslocamento, int limite, CancellationToken cancellationToken)
    {
        if (deslocamento < 0 || limite is < 1 or > 100)
            throw new RegraDeNegocioException("deslocamento >= 0; limite entre 1 e 100.");
        return (await repositorio.ListarAsync(deslocamento, limite, cancellationToken)).Select(Mapear).ToArray();
    }

    public async Task<AgricultorResposta?> ActualizarAsync(Guid id, ActualizarAgricultorPedido pedido, CancellationToken cancellationToken)
    {
        try
        {
            var agricultor = await repositorio.ObterParaActualizarAsync(id, cancellationToken);
            if (agricultor is null) return null;
            servicoDeDominio.Actualizar(agricultor, pedido.Nome, pedido.Telefone, pedido.Email);
            await repositorio.GuardarAlteracoesAsync(cancellationToken);
            return Mapear(agricultor);
        }
        catch (ViolacaoDeInvarianteException exception)
        {
            throw new RegraDeNegocioException(exception.Message);
        }
    }

    public Task<bool> ExcluirAsync(Guid id, CancellationToken cancellationToken) =>
        repositorio.ExcluirAsync(id, cancellationToken);

    private static AgricultorResposta Mapear(Agricultor agricultor) =>
        new(agricultor.Id, agricultor.Nome, agricultor.Telefone, agricultor.Email, agricultor.CriadoEm);
}
