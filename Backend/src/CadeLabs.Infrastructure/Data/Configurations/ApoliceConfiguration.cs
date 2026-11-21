using CadeLabs.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CadeLabs.Infrastructure.Data.Configurations;

public sealed class ApoliceConfiguration : IEntityTypeConfiguration<Apolice>
{
    public void Configure(EntityTypeBuilder<Apolice> builder)
    {
        builder.ToTable("apolices");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(x => x.SimulacaoId).HasColumnName("simulacao_id");
        builder.Property(x => x.AgricultorId).HasColumnName("agricultor_id");
        builder.Property(x => x.ParcelaId).HasColumnName("parcela_id");
        builder.Property(x => x.CampanhaId).HasColumnName("campanha_id");
        builder.Property(x => x.ProdutoId).HasColumnName("produto_id");
        builder.Property(x => x.Numero).HasColumnName("numero").HasMaxLength(80).IsRequired();
        builder.Property(x => x.Estado).HasColumnName("estado").HasConversion<string>().HasMaxLength(24);
        builder.Property(x => x.DataInicio).HasColumnName("data_inicio");
        builder.Property(x => x.DataFim).HasColumnName("data_fim");
        builder.Property(x => x.JanelaInicio).HasColumnName("janela_inicio");
        builder.Property(x => x.JanelaFim).HasColumnName("janela_fim");
        builder.Property(x => x.CapitalAoa).HasColumnName("capital_aoa").HasPrecision(18, 2);
        builder.Property(x => x.PremioAoa).HasColumnName("premio_aoa").HasPrecision(18, 2);
        builder.Property(x => x.RegrasSnapshotJson).HasColumnName("regras_snapshot_json").HasColumnType("jsonb").IsRequired();
        builder.Property(x => x.HashDocumento).HasColumnName("hash_documento").HasMaxLength(128).IsRequired();
        builder.Property(x => x.EmitidaEm).HasColumnName("emitida_em").HasColumnType("timestamp with time zone");
        builder.HasOne<Simulacao>().WithMany().HasForeignKey(x => x.SimulacaoId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Agricultor>().WithMany().HasForeignKey(x => x.AgricultorId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Parcela>().WithMany().HasForeignKey(x => x.ParcelaId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Campanha>().WithMany().HasForeignKey(x => x.CampanhaId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Produto>().WithMany().HasForeignKey(x => x.ProdutoId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => x.Numero).IsUnique().HasDatabaseName("ux_apolices_numero");
        builder.HasIndex(x => x.SimulacaoId).IsUnique().HasDatabaseName("ux_apolices_simulacao_id");
        builder.ToTable(t => t.HasCheckConstraint("ck_apolices_periodo", "data_inicio <= data_fim AND janela_inicio <= janela_fim"));
    }
}
