using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CadeLabs.Infrastructure.Persistence.Configurations;

public class TrabalhoSegundoPlanoConfiguration : IEntityTypeConfiguration<TrabalhoSegundoPlano>
{
    public void Configure(EntityTypeBuilder<TrabalhoSegundoPlano> builder)
    {
        builder.ToTable("trabalhos_segundo_plano");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Tipo).HasConversion<string>().HasMaxLength(40).IsRequired();
        builder.Property(x => x.Estado).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.Mensagem).HasMaxLength(2000).IsRequired();
        builder.Property(x => x.CriadoPor).HasMaxLength(150).IsRequired();
        builder.Property(x => x.EntradaJson).IsRequired();
        builder.Property(x => x.ChaveIdempotencia).HasMaxLength(200);
        builder.Property(x => x.Worker).HasMaxLength(200);
        // Concorrência optimista: reclamar, renovar a posse e gravar o desfecho só ganham se ninguém mexeu entretanto.
        builder.Property(x => x.Versao).IsConcurrencyToken();
        builder.HasIndex(x => x.ChaveIdempotencia).IsUnique();
        // Fila: Pendente com a próxima tentativa vencida, ou EmCurso com a posse expirada.
        builder.HasIndex(x => new { x.Estado, x.ProximaTentativa });
        builder.HasIndex(x => new { x.Estado, x.BloqueadoAte });
        // Paginação por cursor (CreatedAt, Id).
        builder.HasIndex(x => new { x.CreatedAt, x.Id });
    }
}

public class AcumuladoPentadaConfiguration : IEntityTypeConfiguration<AcumuladoPentada>
{
    public void Configure(EntityTypeBuilder<AcumuladoPentada> builder)
    {
        builder.ToTable("acumulados_pentada");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Milimetros).HasPrecision(12, 4);
        builder.Property(x => x.CompletudePct).HasPrecision(5, 2);
        builder.HasOne<LocalObservacao>().WithMany().HasForeignKey(x => x.LocalObservacaoId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<FonteDados>().WithMany().HasForeignKey(x => x.FonteDadosId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.LocalObservacaoId, x.FonteDadosId, x.Inicio }).IsUnique();
        builder.HasIndex(x => new { x.FonteDadosId, x.Inicio });
    }
}

public class ClimatologiaPentadaConfiguration : IEntityTypeConfiguration<ClimatologiaPentada>
{
    public void Configure(EntityTypeBuilder<ClimatologiaPentada> builder)
    {
        builder.ToTable("climatologias_pentada");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.MediaMm).HasPrecision(12, 4);
        builder.Property(x => x.PercentisJson).IsRequired();
        builder.Property(x => x.Metodo).HasMaxLength(1000).IsRequired();
        builder.HasOne<LocalObservacao>().WithMany().HasForeignKey(x => x.LocalObservacaoId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<FonteDados>().WithMany().HasForeignKey(x => x.FonteDadosId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.LocalObservacaoId, x.FonteDadosId, x.PentadaDoAno, x.AnoInicio, x.AnoFim }).IsUnique();
    }
}
