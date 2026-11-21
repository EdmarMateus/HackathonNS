using CadeLabs.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CadeLabs.Infrastructure.Data.Configurations;

public sealed class RegistoAuditoriaConfiguration : IEntityTypeConfiguration<RegistoAuditoria>
{
    public void Configure(EntityTypeBuilder<RegistoAuditoria> builder)
    {
        builder.ToTable("registos_auditoria");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(x => x.UtilizadorId).HasColumnName("utilizador_id");
        builder.Property(x => x.Accao).HasColumnName("accao").HasMaxLength(100).IsRequired();
        builder.Property(x => x.TipoRecurso).HasColumnName("tipo_recurso").HasMaxLength(100).IsRequired();
        builder.Property(x => x.RecursoId).HasColumnName("recurso_id");
        builder.Property(x => x.IdCorrelacao).HasColumnName("id_correlacao").HasMaxLength(100);
        builder.Property(x => x.DetalhesJson).HasColumnName("detalhes_json").HasColumnType("jsonb");
        builder.Property(x => x.OcorridoEm).HasColumnName("ocorrido_em").HasColumnType("timestamp with time zone");
        builder.HasOne<Utilizador>().WithMany().HasForeignKey(x => x.UtilizadorId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.TipoRecurso, x.RecursoId, x.OcorridoEm }).HasDatabaseName("ix_auditoria_recurso_ocorrido");
    }
}
