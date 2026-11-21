using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using CadeLabs.Domain.Services;
using CadeLabs.Api.Extensions;
using CadeLabs.Api.Infrastructure;
using CadeLabs.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace CadeLabs.Api.Controllers;

[ApiController, Route("api/v1/autenticacao")]
public sealed class AutenticacaoController(AppDbContext db, IConfiguration config, JwtKey jwtKey, IWebHostEnvironment environment) : ControllerBase
{
    private static readonly PasswordHasher<Utilizador> Hasher = new();

    [AllowAnonymous, HttpPost("entrar")]
    public async Task<IActionResult> Entrar(EntrarPedido pedido, CancellationToken ct)
    {
        if (environment.IsProduction() && string.IsNullOrWhiteSpace(config["Authentication:Jwt:Key"]) && !config.GetValue<bool>("Demo:UseInMemoryDatabase"))
            return StatusCode(503, new { codigo = "JWT_NAO_CONFIGURADO", mensagem = "Autenticação indisponível até configurar Authentication__Jwt__Key." });
        var email = pedido.Email.Trim().ToLowerInvariant();
        var user = await db.Set<Utilizador>().SingleOrDefaultAsync(x => x.Email == email, ct);
        if (user is null || !user.Activo || Hasher.VerifyHashedPassword(user, user.HashSenha, pedido.Senha) == PasswordVerificationResult.Failed)
            return Unauthorized(new { codigo = "CREDENCIAIS_INVALIDAS", mensagem = "Email ou senha inválidos." });
        var expires = DateTimeOffset.UtcNow.AddHours(8);
        var claims = new[] { new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()), new Claim(ClaimTypes.Name, user.Nome),
            new Claim(ClaimTypes.Email, user.Email), new Claim(ClaimTypes.Role, user.Perfil.ToString()),
            new Claim("agricultorId", user.AgricultorId?.ToString() ?? "") };
        var token = new JwtSecurityToken(config["Authentication:Jwt:Issuer"] ?? "cadelabs",
            config["Authentication:Jwt:Audience"] ?? "cadelabs-frontend", claims,
            DateTime.UtcNow.AddSeconds(-5), expires.UtcDateTime,
            new SigningCredentials(new SymmetricSecurityKey(jwtKey.Value), SecurityAlgorithms.HmacSha256));
        return Ok(new
        {
            token = new JwtSecurityTokenHandler().WriteToken(token),
            expiraEm = expires,
            perfil = user.Perfil.ToString(),
            agricultorId = user.AgricultorId
        });
    }

    [AllowAnonymous, HttpPost("registar-agricultor")]
    public async Task<IActionResult> Registar(RegistarAgricultorPedido pedido, CancellationToken ct)
    {
        if (pedido.Senha.Length < 10) return BadRequest(new { codigo = "VALIDACAO", mensagem = "A senha deve ter pelo menos 10 caracteres." });
        var email = pedido.Email.Trim().ToLowerInvariant();
        if (await db.Set<Utilizador>().AnyAsync(x => x.Email == email, ct)) return Conflict(new { codigo = "CONFLITO", mensagem = "Não foi possível criar a conta com estes dados." });
        var agricultor = new AgricultorDomainService().Criar(pedido.Nome, pedido.Telefone, email);
        var provisional = Utilizador.Criar(Guid.NewGuid(), agricultor.Id, pedido.Nome.Trim(), email, "pending", PerfilUtilizadorEnum.Cliente, DateTimeOffset.UtcNow);
        var user = Utilizador.Criar(provisional.Id, agricultor.Id, pedido.Nome.Trim(), email,
            Hasher.HashPassword(provisional, pedido.Senha), PerfilUtilizadorEnum.Cliente, DateTimeOffset.UtcNow);
        db.Add(agricultor); db.Add(user);
        Auditar.Registar(db, User, HttpContext, "AgricultorRegistado", "Agricultor", agricultor.Id, new { utilizadorId = user.Id });
        await db.SaveChangesAsync(ct);
        return Created("/api/v1/autenticacao/eu", new { agricultorId = agricultor.Id, utilizadorId = user.Id });
    }

    [Authorize, HttpGet("eu")]
    public async Task<IActionResult> Eu(CancellationToken ct)
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(id, out var userId)) return Unauthorized();
        var user = await db.Set<Utilizador>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == userId && x.Activo, ct);
        return user is null ? Unauthorized() : Ok(new { user.Id, user.Nome, user.Email, perfil = user.Perfil.ToString(), user.AgricultorId });
    }

}

public sealed record EntrarPedido(string Email, string Senha);
public sealed record RegistarAgricultorPedido(string Nome, string Telefone, string Email, string Senha);
