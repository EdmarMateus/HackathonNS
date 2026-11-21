using System.Security.Claims;
using System.Text.Json;
using CadeLabs.Domain.Entities;
using CadeLabs.Infrastructure.Data;

namespace CadeLabs.Api.Infrastructure;

public static class Auditar
{
    public static void Registar(AppDbContext db, ClaimsPrincipal user, HttpContext context,
        string action, string resource, Guid id, object? details = null)
    {
        Guid? userId = Guid.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var parsed) ? parsed : null;
        db.Add(RegistoAuditoria.Criar(Guid.NewGuid(), userId, action, resource, id,
            context.TraceIdentifier, details is null ? null : JsonSerializer.Serialize(details), DateTimeOffset.UtcNow));
    }
}
