using System.Net;
using System.Net.Http.Json;
using CadeLabs.Application.Dtos.Requests;
using CadeLabs.Application.Dtos.Responses;
using CadeLabs.Application.Interfaces;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace CadeLabs.Tests.Integration;

public sealed class AgricultorRouteTests
{
    [Fact]
    public async Task GetListaAgricultoresNaRotaPortuguesa()
    {
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IAgricultorService>();
                services.AddSingleton<IAgricultorService, AgricultorServiceDeTeste>();
            }));
        using var client = factory.CreateClient();
        TestJwt.AddGestor(client);

        var response = await client.GetAsync("/api/v1/agricultores");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Single((await response.Content.ReadFromJsonAsync<AgricultorResposta[]>())!);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/v1/farmers")).StatusCode);
    }

    private sealed class AgricultorServiceDeTeste : IAgricultorService
    {
        public Task<AgricultorResposta> CriarAsync(CriarAgricultorPedido pedido, CancellationToken cancellationToken) =>
            throw new NotImplementedException();

        public Task<AgricultorResposta?> ObterAsync(Guid id, CancellationToken cancellationToken) =>
            Task.FromResult<AgricultorResposta?>(null);

        public Task<IReadOnlyList<AgricultorResposta>> ListarAsync(int deslocamento, int limite, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<AgricultorResposta>>(
                [new(Guid.NewGuid(), "Agricultor Teste", "+244 923123456", null, DateTimeOffset.UnixEpoch)]);

        public Task<AgricultorResposta?> ActualizarAsync(Guid id, ActualizarAgricultorPedido pedido, CancellationToken cancellationToken) =>
            Task.FromResult<AgricultorResposta?>(null);

        public Task<bool> ExcluirAsync(Guid id, CancellationToken cancellationToken) => Task.FromResult(false);
    }
}
