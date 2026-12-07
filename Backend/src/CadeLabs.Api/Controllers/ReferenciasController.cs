using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Extensions;
using CadeLabs.Domain.Enums;
using Microsoft.AspNetCore.Mvc;

namespace CadeLabs.Api.Controllers;

[ApiController]
[Route("api/v1")]
public class ReferenciasController : ControllerBase
{
    [HttpGet("provincias")]
    public ActionResult<IReadOnlyList<OpcaoResponse>> Provincias() =>
        Ok(EnumExtensions.ToOpcoes<Provincia>());

    [HttpGet("culturas")]
    public ActionResult<IReadOnlyList<OpcaoResponse>> Culturas() =>
        Ok(EnumExtensions.ToOpcoes<Cultura>());
}
