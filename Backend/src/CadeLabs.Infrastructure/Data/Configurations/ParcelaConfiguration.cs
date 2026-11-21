using CadeLabs.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CadeLabs.Infrastructure.Data.Configurations;

public sealed class ParcelaConfiguration : IEntityTypeConfiguration<Parcela>
{
    public void Configure(EntityTypeBuilder<Parcela> builder)
    {
        builder.ToTable("parcelas");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(x => x.AgricultorId).HasColumnName("agricultor_id");
        builder.Property(x => x.Nome).HasColumnName("nome").HasMaxLength(160).IsRequired();
        builder.Property(x => x.AreaHectares).HasColumnName("area_hectares").HasPrecision(14, 4);
        builder.Property(x => x.Latitude).HasColumnName("latitude").HasPrecision(10, 7);
        builder.Property(x => x.Longitude).HasColumnName("longitude").HasPrecision(10, 7);
        builder.Property(x => x.CriadaEm).HasColumnName("criada_em").HasColumnType("timestamp with time zone");
        builder.HasOne<Agricultor>().WithMany().HasForeignKey(x => x.AgricultorId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => x.AgricultorId).HasDatabaseName("ix_parcelas_agricultor_id");
        builder.ToTable(t => t.HasCheckConstraint("ck_parcelas_area_positiva", "area_hectares > 0"));
        builder.ToTable(t => t.HasCheckConstraint("ck_parcelas_latitude", "latitude >= -90 AND latitude <= 90"));
        builder.ToTable(t => t.HasCheckConstraint("ck_parcelas_longitude", "longitude >= -180 AND longitude < 180"));
    }
}
