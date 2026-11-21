using CadeLabs.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CadeLabs.Infrastructure.Data.Configurations;

public sealed class DecisaoOperadorConfiguration : IEntityTypeConfiguration<DecisaoOperador>
{
    public void Configure(EntityTypeBuilder<DecisaoOperador> builder)
    {
        builder.ToTable("decisoes_operador");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(x => x.SinistroId).HasColumnName("sinistro_id");
        builder.Property(x => x.UtilizadorId).HasColumnName("utilizador_id");
        builder.Property(x => x.Accao).HasColumnName("accao").HasMaxLength(32).IsRequired();
        builder.Property(x => x.Motivo).HasColumnName("motivo").HasMaxLength(2000).IsRequired();
        builder.Property(x => x.RegistadaEm).HasColumnName("registada_em").HasColumnType("timestamp with time zone");
        builder.HasOne<Sinistro>().WithMany().HasForeignKey(x => x.SinistroId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Utilizador>().WithMany().HasForeignKey(x => x.UtilizadorId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.SinistroId, x.RegistadaEm }).HasDatabaseName("ix_decisoes_sinistro_data");
    }
}
