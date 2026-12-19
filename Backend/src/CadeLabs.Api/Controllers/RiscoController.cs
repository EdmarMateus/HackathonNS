using CadeLabs.Api.Seguranca;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CadeLabs.Api.Controllers;

/// <summary>Risco por localização e acumulação de capital (Anexo A.2 e A.4), para o Gestor e o Operador.</summary>
[Authorize(Policy = Politicas.PodeVerCarteira)]
[ApiController]
[Route("api/v1/risco")]
public class RiscoController(IRiscoService service) : ControllerBase
{
    /// <summary>Perda esperada, volatilidade, frequência, taxa comercial e estado de cada estação com série e célula já cotada.</summary>
    [HttpGet("localizacoes")]
    public async Task<ActionResult<RiscoLocalizacoesResponse>> Localizacoes(CancellationToken ct) => Ok(await service.LocalizacoesAsync(ct));

    /// <summary>Capital na próxima cobertura à venda, por célula de 0,05° e por província, com o limite de cada uma.</summary>
    [HttpGet("acumulacao")]
    public async Task<ActionResult<AcumulacaoResponse>> Acumulacao(CancellationToken ct) => Ok(await service.AcumulacaoAsync(ct));
}
