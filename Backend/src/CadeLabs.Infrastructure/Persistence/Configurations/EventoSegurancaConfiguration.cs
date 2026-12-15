using CadeLabs.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CadeLabs.Infrastructure.Persistence.Configurations;

public class EventoSegurancaConfiguration : IEntityTypeConfiguration<EventoSeguranca>
{
    public void Configure(EntityTypeBuilder<EventoSeguranca> builder)
    {
        builder.ToTable("eventos_seguranca");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Tipo).HasConversion<string>().HasMaxLength(40).IsRequired();
        builder.Property(x => x.EmailMascarado).HasMaxLength(160);
        builder.Property(x => x.Actor).HasMaxLength(150).IsRequired();
        builder.Property(x => x.Ip).HasMaxLength(64);
        builder.Property(x => x.UserAgent).HasMaxLength(300);
        builder.Property(x => x.CorrelationId).HasMaxLength(64);
        builder.Property(x => x.Detalhe).HasMaxLength(1000).IsRequired();
        builder.HasIndex(x => x.Em);
        builder.HasIndex(x => new { x.Tipo, x.Em });
        builder.HasIndex(x => new { x.UtilizadorId, x.Em });
        // Sem chave estrangeira: o registo sobrevive à conta.
    }
}
