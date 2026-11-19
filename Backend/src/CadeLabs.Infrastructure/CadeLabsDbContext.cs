using Microsoft.EntityFrameworkCore;

namespace CadeLabs.Infrastructure;

public sealed class CadeLabsDbContext(DbContextOptions<CadeLabsDbContext> options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasPostgresExtension("postgis");
    }
}
