using CadeLabs.Api.Seguranca;
using CadeLabs.Application.DTOs.Request;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Services;
using CadeLabs.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CadeLabs.Api.Controllers;

/// <summary>Backtest histórico e calibração de fontes (fecho dos dados, D9). O Gestor executa; o Operador lê.</summary>
[ApiController]
[Route("api/v1")]
public class BacktestCalibracaoController(IBacktestCalibracaoService service) : ControllerBase
{
    /// <summary>Pede o backtest (202 com o trabalho). Resultado em GET /backtest/{id} quando Concluido.</summary>
    [Authorize(Policy = Politicas.PodeHomologar)]
    [HttpPost("backtest")]
    public async Task<ActionResult<TrabalhoResponse>> Backtest(BacktestRequest request, CancellationToken ct)
    {
        var t = await service.PedirBacktestAsync(request, ct);
        return Accepted($"/api/v1/backtest/{t.Id}", t);
    }

    /// <summary>Estado e resultado: anos, frequências por nível (Wilson 95 %), perda empírica contra a assumida, loss ratio, AMOSTRA_PEQUENA.</summary>
    [Authorize(Policy = Politicas.PodeVerCarteira)]
    [HttpGet("backtest/{id:guid}")]
    public async Task<ActionResult<TrabalhoResponse>> GetBacktest(Guid id, CancellationToken ct) => Ok(await service.GetAsync(id, TipoTrabalho.Backtest, ct));

    /// <summary>Pede a calibração das fontes contra a referência (202). Grava margens Proposta; nunca promove nada.</summary>
    [Authorize(Policy = Politicas.PodeHomologar)]
    [HttpPost("calibracao/executar")]
    public async Task<ActionResult<TrabalhoResponse>> Calibrar(CalibracaoRequest request, CancellationToken ct)
    {
        var t = await service.PedirCalibracaoAsync(request, ct);
        return Accepted($"/api/v1/calibracao/{t.Id}", t);
    }

    [Authorize(Policy = Politicas.PodeVerCarteira)]
    [HttpGet("calibracao/{id:guid}")]
    public async Task<ActionResult<TrabalhoResponse>> GetCalibracao(Guid id, CancellationToken ct) => Ok(await service.GetAsync(id, TipoTrabalho.Calibracao, ct));

    /// <summary>Cria versões Provisorio de FONTES_TOLERANCIA_MM e MARGEM_ERRO_FONTE_MM a partir da calibração. Nunca promove.</summary>
    [Authorize(Policy = Politicas.PodeHomologar)]
    [HttpPost("calibracao/{id:guid}/propor-parametros")]
    public async Task<ActionResult<IReadOnlyList<ParametroActuarialResponse>>> Propor(Guid id, ProporParametrosRequest request, CancellationToken ct) =>
        Ok(await service.ProporParametrosAsync(id, request, ct));
}
