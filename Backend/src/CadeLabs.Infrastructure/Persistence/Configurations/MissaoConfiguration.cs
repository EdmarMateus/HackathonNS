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
        builder.Property(x => x.Referencia).HasMaxLength(30);
        builder.HasIndex(x => x.Referencia).IsUnique().HasFilter("\"Referencia\" IS NOT NULL");
        builder.Property(x => x.Objectivo).HasMaxLength(1000);
        builder.Property(x => x.EstadoVisita).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.MotivoVisita).HasMaxLength(500);
        builder.Property(x => x.PreparacaoJson).HasMaxLength(4000);
        builder.Property(x => x.ImpedimentoTipo).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.ImpedimentoDescricao).HasMaxLength(1000);
        builder.Property(x => x.EstadoRelatorio).HasConversion<string>().HasMaxLength(30);
        builder.Property(x => x.RelatorioAprovadoPor).HasMaxLength(150);
        builder.HasOne<Caso>().WithMany().HasForeignKey(x => x.CasoId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => x.CasoId);
        // No máximo uma vistoria activa por proposta.
        builder.HasOne<Proposta>().WithMany().HasForeignKey(x => x.PropostaId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => x.PropostaId).IsUnique().HasFilter("\"PropostaId\" IS NOT NULL AND \"Estado\" <> 'Cancelada'");
    }
}
