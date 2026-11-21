using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CadeLabs.Api.Controllers;

[ApiController, Authorize, Route("api/v1/catalogo")]
public sealed class CatalogoController : ControllerBase
{
    [HttpGet]
    public IActionResult Obter() => Ok(new
    {
        culturas = new[] { "Milho", "Feijão", "Massango", "Massambala", "Mandioca" },
        sistemasProducao = new[] { "Sequeiro", "Regadio" },
        provincias = new[] { "Bengo", "Benguela", "Bié", "Cabinda", "Cuando", "Cubango", "Cuanza Norte", "Cuanza Sul", "Cunene", "Huambo", "Huíla", "Icolo e Bengo", "Luanda", "Lunda Norte", "Lunda Sul", "Malanje", "Moxico", "Moxico Leste", "Namibe", "Uíge", "Zaire" },
        tiposRisco = new[] { "Seca", "ExcessoChuva" }
    });
}
