using CadeLabs.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CadeLabs.Infrastructure.Persistence.Configurations;

public class MissaoConfiguration : IEntityTypeConfiguration<Missao>
{
    public void Configure(EntityTypeBuilder<Missao> builder)
    {
        builder.ToTable("missoes");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Tipo).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.Estado).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.Instrucoes).HasMaxLength(2000).IsRequired();
        builder.Property(x => x.Relatorio).HasMaxLength(8000);
        builder.Property(x => x.MotivoCancelamento).HasMaxLength(500);
        builder.HasOne<Parcela>().WithMany().HasForeignKey(x => x.ParcelaId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<EventoSinistro>().WithMany().HasForeignKey(x => x.EventoSinistroId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Utilizador>().WithMany().HasForeignKey(x => x.InspectorId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.InspectorId, x.Estado });
        builder.HasIndex(x => x.ParcelaId);
    }
}
