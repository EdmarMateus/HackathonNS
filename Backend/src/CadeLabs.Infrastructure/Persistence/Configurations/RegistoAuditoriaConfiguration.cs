using CadeLabs.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CadeLabs.Infrastructure.Persistence.Configurations;

public class RegistoAuditoriaConfiguration : IEntityTypeConfiguration<RegistoAuditoria>
{
    public void Configure(EntityTypeBuilder<RegistoAuditoria> builder)
    {
        builder.ToTable("registos_auditoria");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Perfil).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.Actor).HasMaxLength(150).IsRequired();
        builder.Property(x => x.Accao).HasMaxLength(60).IsRequired();
        builder.Property(x => x.Entidade).HasMaxLength(60).IsRequired();
        builder.Property(x => x.Detalhe).HasMaxLength(2000).IsRequired();
        builder.HasIndex(x => x.Em);
        builder.HasIndex(x => new { x.Entidade, x.EntidadeId });
    }
}
