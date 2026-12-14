using Microsoft.AspNetCore.Authorization;
using CadeLabs.Api.Seguranca;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace CadeLabs.Api.Controllers;

/// <summary>Parâmetros actuariais: números que afectam decisões (critérios do gate de homologação, etc.), com estado e versão.</summary>
[ApiController]
[Route("api/v1/parametros")]
public class ParametrosController(IParametroActuarialService service) : ControllerBase
{
    [Authorize(Policy = Politicas.PodeVerCarteira)]
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ParametroActuarialResponse>>> List(CancellationToken ct) => Ok(await service.ListAsync(ct));

    [Authorize(Policy = Politicas.PodeVerCarteira)]
    [HttpGet("{codigo}")]
    public async Task<ActionResult<ParametroActuarialResponse>> Get(string codigo, CancellationToken ct) => Ok(await service.GetAsync(codigo, ct));

    /// <summary>Altera valor, estado ou validade. Sobe a versão e fica na auditoria. Ex.: { "valor": 2.5, "estado": "Calibrado", "motivo": "..." }.</summary>
    [Authorize(Policy = Politicas.PodeConfigurar)]
    [HttpPut("{codigo}")]
    public async Task<ActionResult<ParametroActuarialResponse>> Alterar(string codigo, AlterarParametroRequest request, CancellationToken ct) =>
        Ok(await service.AlterarAsync(codigo, request, ct));
}
