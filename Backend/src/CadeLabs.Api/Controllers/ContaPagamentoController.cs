using CadeLabs.Api.Seguranca;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CadeLabs.Api.Controllers;

/// <summary>Conta onde o cliente recebe as indemnizações (Anexo A.6).</summary>
[Authorize(Policy = Politicas.PodeVerDadosProprios)]
[ApiController]
[Route("api/v1/agricultores/{id:guid}/conta-pagamento")]
public class ContaPagamentoController(IAgricultorService service) : ControllerBase
{
    /// <summary>Conta actual, com o número mascarado para quem não é o próprio nem o Operador. Só o próprio e os funcionários a vêem.</summary>
    [HttpGet]
    public async Task<ActionResult<ContaPagamentoResponse>> Get(Guid id, CancellationToken ct) => Ok(await service.GetContaAsync(id, ct));

    /// <summary>Guarda e valida (simulação) um IBAN angolano ou um número Multicaixa Express. Só o próprio ou o Operador.</summary>
    [HttpPut]
    public async Task<ActionResult<ContaPagamentoResponse>> Definir(Guid id, DefinirContaPagamentoRequest request, CancellationToken ct) =>
        Ok(await service.DefinirContaAsync(id, request, ct));
}
