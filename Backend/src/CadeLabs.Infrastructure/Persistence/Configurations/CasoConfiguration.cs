using CadeLabs.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CadeLabs.Infrastructure.Persistence.Configurations;

public class CasoConfiguration : IEntityTypeConfiguration<Caso>
{
    public void Configure(EntityTypeBuilder<Caso> builder)
    {
        builder.ToTable("casos");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Numero).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Tipo).HasConversion<string>().HasMaxLength(40).IsRequired();
        builder.Property(x => x.Estado).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.Prioridade).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.Origem).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.Assunto).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Descricao).HasMaxLength(4000).IsRequired();
        builder.Property(x => x.MotivoPrioridade).HasMaxLength(500);
        builder.HasOne<Agricultor>().WithMany().HasForeignKey(x => x.AgricultorId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Apolice>().WithMany().HasForeignKey(x => x.ApoliceId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => x.Sequencia).IsUnique();
        builder.HasIndex(x => x.Numero).IsUnique();
        builder.HasIndex(x => new { x.Estado, x.Tipo });
        builder.Property(x => x.Referencia).HasMaxLength(30);
        builder.HasIndex(x => x.Referencia).IsUnique().HasFilter("\"Referencia\" IS NOT NULL");
        builder.Property(x => x.AssuntoCodigo).HasMaxLength(40);
        builder.Property(x => x.Classificacao).HasMaxLength(200);
        builder.Property(x => x.TriadoPor).HasMaxLength(150);
        builder.HasIndex(x => new { x.Estado, x.PrazoResposta });
    }
}

public class CasoEventoConfiguration : IEntityTypeConfiguration<CasoEvento>
{
    public void Configure(EntityTypeBuilder<CasoEvento> builder)
    {
        builder.ToTable("caso_eventos");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Autor).HasMaxLength(150).IsRequired();
        builder.Property(x => x.Perfil).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.Tipo).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.Texto).HasMaxLength(4000).IsRequired();
        builder.HasOne<Caso>().WithMany().HasForeignKey(x => x.CasoId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(x => new { x.CasoId, x.Em });
    }
}
