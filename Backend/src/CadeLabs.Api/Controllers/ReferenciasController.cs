using Microsoft.AspNetCore.Authorization;
using CadeLabs.Api.Seguranca;
using CadeLabs.Application.Calculators.Indicadores;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Extensions;
using CadeLabs.Application.Interfaces;
using CadeLabs.Application.Mappers;
using CadeLabs.Domain.Catalogos;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.ValueObjects;
using Microsoft.AspNetCore.Mvc;

namespace CadeLabs.Api.Controllers;

[AllowAnonymous]
[ApiController]
[Route("api/v1")]
[CadeLabs.Api.Infra.CacheCurta(CadeLabs.Application.Interfaces.IVersoesRecursos.Catalogos)]
public class ReferenciasController(IProdutoService produtoService) : ControllerBase
{
    [HttpGet("provincias")]
    public ActionResult<IReadOnlyList<OpcaoResponse>> Provincias() =>
        Ok(CatalogoProvincias.Suportadas.ToOpcoes());

    [HttpGet("culturas")]
    public ActionResult<IReadOnlyList<OpcaoResponse>> Culturas() =>
        Ok(EnumExtensions.ToOpcoes<Cultura>());

    /// <summary>Catálogo oficial das 21 províncias, com indicação das actualmente suportadas nos seletores operacionais.</summary>
    [HttpGet("catalogos/provincias")]
    public IActionResult CatalogoDeProvincias() => Ok(new
    {
        versao = CatalogoProvincias.Versao,
        versaoAntiga = CatalogoProvincias.VersaoAntiga,
        nota = "Pontos de referência aproximados das capitais (não são estações). Região de chuva por província: a confirmar com o INAMET.",
        provincias = CatalogoProvincias.Todas.Select(p => new
        {
            codigo = p.Provincia,
            nome = p.Nome,
            capital = p.Capital,
            latitude = p.Latitude,
            longitude = p.Longitude,
            suportada = CatalogoProvincias.Suportadas.Contains(p.Provincia),
            provinciaAntiga = p.ProvinciaAntiga,
            regiaoCodigo = p.RegiaoCodigo,
            regiaoNome = CatalogoRegioes.Obter(p.RegiaoCodigo)!.Nome
        }),
        antigas = CatalogoProvincias.Antigas.Select(a => new { nome = a, novas = CatalogoProvincias.DaAntiga(a) })
    });

    /// <summary>Sete regiões de chuva do INAMET com a janela da época chuvosa (a confirmar).</summary>
    [HttpGet("catalogos/regioes")]
    public IActionResult Regioes() => Ok(new
    {
        versao = CatalogoRegioes.Versao,
        regioes = CatalogoRegioes.Todas.Select(FonteChuvaMapper.ToResponse)
    });

    /// <summary>Culturas com o produto activo (se houver) e os índices disponíveis.</summary>
    [HttpGet("catalogos/culturas")]
    public async Task<IActionResult> CatalogoDeCulturas(CancellationToken ct)
    {
        var produtos = await produtoService.ListAsync(false, ct);
        return Ok(Enum.GetValues<Cultura>().Select(c => new
        {
            codigo = c,
            nome = c.GetDescription(),
            produtos = produtos.Where(p => p.Cultura == c).Select(p => new { p.Id, p.Nome, p.RegiaoCodigo, p.RegiaoNome, p.Demo })
        }));
    }

    [HttpGet("catalogos/unidades-area")]
    public IActionResult UnidadesArea() => Ok(Enum.GetValues<UnidadeArea>().Select(u => new
    {
        codigo = Area.Codigo(u),
        sigla = Area.Sigla(u),
        hectaresPorUnidade = Area.ParaHectares(1m, u)
    }));

    [HttpGet("catalogos/indices")]
    public IActionResult Indices() => Ok(Enum.GetValues<TipoIndice>().Select(t =>
    {
        var i = CatalogoIndicadores.Para(t);
        return new { codigo = t, nome = i.Nome, unidade = i.Unidade, maiorEPior = i.MaiorEPior, porque = i.Porque, disponivel = t != TipoIndice.Spi };
    }));
}
