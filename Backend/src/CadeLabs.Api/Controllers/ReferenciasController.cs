using Microsoft.AspNetCore.Authorization;
using CadeLabs.Api.Seguranca;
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
public class ReferenciasController(IProdutoService produtoService, CadeLabs.Application.Subscricao.ICulturasProvinciaService culturas) : ControllerBase
{
    [HttpGet("provincias")]
    public ActionResult<IReadOnlyList<OpcaoResponse>> Provincias() =>
        Ok(CatalogoProvincias.Suportadas.ToOpcoes());

    [HttpGet("culturas")]
    public ActionResult<IReadOnlyList<OpcaoResponse>> Culturas() =>
        Ok(CatalogoCulturas.Suportadas.ToOpcoes());

    /// <summary>Catálogo das províncias suportadas no MVP, com capital, ponto de referência, região de chuva e municípios/regiões.</summary>
    [HttpGet("catalogos/provincias")]
    public IActionResult CatalogoDeProvincias() => Ok(new
    {
        versao = CatalogoProvincias.Versao,
        versaoAntiga = CatalogoProvincias.VersaoAntiga,
        nota = "Pontos de referência aproximados das capitais (não são estações). Região de chuva por província: a confirmar com o INAMET.",
        provincias = CatalogoProvincias.Todas
            .Where(p => CatalogoProvincias.Suportada(p.Provincia))
            .Select(p => new
            {
                codigo = p.Provincia,
                nome = p.Nome,
                capital = p.Capital,
                latitude = p.Latitude,
                longitude = p.Longitude,
                suportada = true,
                provinciaAntiga = p.ProvinciaAntiga,
                regiaoCodigo = p.RegiaoCodigo,
                regiaoNome = CatalogoRegioes.Obter(p.RegiaoCodigo)!.Nome,
                municipios = CatalogoMunicipios.De(p.Provincia)
            }),
        antigas = CatalogoProvincias.Antigas.Select(a => new { nome = a, novas = CatalogoProvincias.DaAntiga(a) })
    });

    /// <summary>Municípios/regiões suportados por província no MVP (use ?provincia=Huila para filtrar).</summary>
    [HttpGet("catalogos/municipios")]
    public IActionResult Municipios([FromQuery] string? provincia = null)
    {
        if (!string.IsNullOrWhiteSpace(provincia))
        {
            var p = CatalogoProvincias.Ler(provincia);
            if (p is null || !CatalogoProvincias.Suportada(p.Value))
                return BadRequest(new { codigo = "PROVINCIA_NAO_SUPORTADA", mensagem = "Província inválida ou fora do âmbito actual (Cuanza Sul, Huíla, Icolo e Bengo)." });
            var info = CatalogoProvincias.Obter(p.Value);
            return Ok(new
            {
                provincia = p.Value.ToString(),
                provinciaNome = info.Nome,
                municipios = CatalogoMunicipios.De(p.Value)
            });
        }
        return Ok(CatalogoProvincias.Suportadas.Select(p =>
        {
            var info = CatalogoProvincias.Obter(p);
            return new
            {
                provincia = p.ToString(),
                provinciaNome = info.Nome,
                municipios = CatalogoMunicipios.De(p)
            };
        }));
    }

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
        return Ok(CatalogoCulturas.Suportadas.Select(c => new
        {
            codigo = c,
            nome = c.GetDescription(),
            produtos = produtos.Where(p => p.Cultura == c).Select(p => new { p.Id, p.Nome, p.RegiaoCodigo, p.RegiaoNome, p.Demo })
        }));
    }

    /// <summary>Culturas à venda em cada província, segundo a aptidão do solo do GGPN. Sem nenhuma, o aviso diz porquê.</summary>
    [HttpGet("catalogos/culturas-por-provincia")]
    public async Task<ActionResult<IReadOnlyList<CadeLabs.Application.Subscricao.CulturasProvinciaResponse>>> CulturasPorProvincia(CancellationToken ct) =>
        Ok(await culturas.ListAsync(ct));

    /// <summary>Contornos das três províncias do piloto em GeoJSON: são os limites com que a API aceita ou recusa uma parcela.</summary>
    [HttpGet("catalogos/limites-piloto")]
    public ContentResult LimitesPiloto([FromServices] ICamadasPiloto camadas) => Content(camadas.LimitesGeoJson, "application/geo+json");

    [HttpGet("catalogos/unidades-area")]
    public IActionResult UnidadesArea() => Ok(Enum.GetValues<UnidadeArea>().Select(u => new
    {
        codigo = Area.Codigo(u),
        sigla = Area.Sigla(u),
        hectaresPorUnidade = Area.ParaHectares(1m, u)
    }));
}
