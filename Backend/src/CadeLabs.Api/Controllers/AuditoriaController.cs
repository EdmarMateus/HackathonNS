using Microsoft.AspNetCore.Authorization;
using CadeLabs.Api.Seguranca;
using CadeLabs.Application.DTOs.Response;
using CadeLabs.Application.Interfaces;
using CadeLabs.Domain.Enums;
using Microsoft.AspNetCore.Mvc;

namespace CadeLabs.Api.Controllers;

[Authorize(Policy = Politicas.PodeVerCarteira)]
[ApiController]
[Route("api/v1/auditoria")]
public class AuditoriaController(IAuditoriaService service) : ControllerBase
{
    /// <param name="entidade">Apolice, Produto, Caso, Indemnizacao, Demo, Missao.</param>
    /// <param name="actor">Parte do nome de quem agiu (sem distinguir maiúsculas).</param>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<RegistoAuditoriaResponse>>> List(
        [FromQuery] string? entidade, [FromQuery] string? actor, [FromQuery] int limit = 100, CancellationToken ct = default) =>
        Ok(await service.ListAsync(entidade, actor, limit, ct));

    /// <summary>Auditoria de segurança (só o Gestor): entradas, bloqueios, refresh reutilizado, contas, palavra-passe, chaves.</summary>
    /// <param name="tipo">EntradaComSucesso, EntradaFalhada, BloqueioTemporario, RefreshReutilizado, ContaCriada, EstadoContaAlterado, PalavraPasseAlterada, Saida, ChaveAssinaturaRodada.</param>
    /// <param name="utilizador">Id ou email da conta.</param>
    [Authorize(Policy = Politicas.PodeVerAuditoriaSeguranca)]
    [HttpGet("seguranca")]
    public async Task<ActionResult<IReadOnlyList<EventoSegurancaResponse>>> Seguranca(
        [FromServices] IAuditoriaSegurancaService seguranca, [FromQuery] TipoEventoSeguranca? tipo, [FromQuery] string? utilizador,
        [FromQuery] int limit = 100, CancellationToken ct = default) =>
        Ok(await seguranca.ListAsync(tipo, utilizador, limit, ct));
}
