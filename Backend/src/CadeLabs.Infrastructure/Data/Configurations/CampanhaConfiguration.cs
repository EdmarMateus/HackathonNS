using CadeLabs.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CadeLabs.Infrastructure.Data.Configurations;

public sealed class CampanhaConfiguration : IEntityTypeConfiguration<Campanha>
{
    public void Configure(EntityTypeBuilder<Campanha> builder)
    {
        builder.ToTable("campanhas");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(x => x.ParcelaId).HasColumnName("parcela_id");
        builder.Property(x => x.ProdutoId).HasColumnName("produto_id");
        builder.Property(x => x.Nome).HasColumnName("nome").HasMaxLength(160).IsRequired();
        builder.Property(x => x.Cultura).HasColumnName("cultura").HasMaxLength(100).IsRequired();
        builder.Property(x => x.SistemaProducao).HasColumnName("sistema_producao").HasMaxLength(80).IsRequired();
        builder.Property(x => x.DataPlantio).HasColumnName("data_plantio");
        builder.Property(x => x.DataInicio).HasColumnName("data_inicio");
        builder.Property(x => x.DataFim).HasColumnName("data_fim");
        builder.Property(x => x.Estado).HasColumnName("estado").HasConversion<string>().HasMaxLength(24);
        builder.Property(x => x.CriadaEm).HasColumnName("criada_em").HasColumnType("timestamp with time zone");
        builder.HasOne<Parcela>().WithMany().HasForeignKey(x => x.ParcelaId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Produto>().WithMany().HasForeignKey(x => x.ProdutoId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.ParcelaId, x.DataInicio }).HasDatabaseName("ix_campanhas_parcela_inicio");
        builder.ToTable(t => t.HasCheckConstraint("ck_campanhas_periodo", "data_inicio <= data_fim"));
    }
}
