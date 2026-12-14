using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Extensions;
using CadeLabs.Domain.Exceptions;
using Microsoft.AspNetCore.Mvc;

namespace CadeLabs.Api.Controllers;

/// <summary>Valores aceites pela API em cada enum do domínio (codigo) e o texto para mostrar (nome).</summary>
[ApiController]
[Route("api/v1/enums")]
[Tags("Enums")]
public class EnumsController : ControllerBase
{
    /// <summary>Todos os enums do domínio: nome do enum → lista de { codigo, nome }.</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyDictionary<string, IReadOnlyList<OpcaoResponse>>>(StatusCodes.Status200OK)]
    public ActionResult<IReadOnlyDictionary<string, IReadOnlyList<OpcaoResponse>>> Todos() => Ok(CatalogoEnums.Todos);

    /// <summary>Valores de um enum (ex.: PapelFonte, Provincia, Granularidade, MetodoCalibracao). O nome não distingue maiúsculas.</summary>
    [HttpGet("{nome}")]
    [ProducesResponseType<IReadOnlyList<OpcaoResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public ActionResult<IReadOnlyList<OpcaoResponse>> Obter(string nome) =>
        Ok(CatalogoEnums.Obter(nome) ?? throw new NotFoundException(
            $"Enum \"{nome}\" desconhecido. Disponíveis: {string.Join(", ", CatalogoEnums.Todos.Keys)}."));
}
