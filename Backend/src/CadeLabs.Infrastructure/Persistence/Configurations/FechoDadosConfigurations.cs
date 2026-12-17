using CadeLabs.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CadeLabs.Infrastructure.Persistence.Configurations;

public class ConflitoObservacaoConfiguration : IEntityTypeConfiguration<ConflitoObservacao>
{
    public void Configure(EntityTypeBuilder<ConflitoObservacao> builder)
    {
        builder.ToTable("conflitos_observacao");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.MilimetrosGravado).HasPrecision(12, 4);
        builder.Property(x => x.MilimetrosNovo).HasPrecision(12, 4);
        builder.Property(x => x.VersaoNova).HasMaxLength(100).IsRequired();
        builder.Property(x => x.HashOrigemNovo).HasMaxLength(64).IsRequired();
        builder.Property(x => x.LinhaOrigemNovo).HasMaxLength(60);
        builder.Property(x => x.Estado).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.MotivoResolucao).HasMaxLength(500);
        builder.Property(x => x.ResolvidoPor).HasMaxLength(200);
        builder.HasOne<FonteDados>().WithMany().HasForeignKey(x => x.FonteDadosId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<LocalObservacao>().WithMany().HasForeignKey(x => x.LocalObservacaoId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ObservacaoPrecipitacao>().WithMany().HasForeignKey(x => x.ObservacaoId).OnDelete(DeleteBehavior.Restrict);
        // O mesmo valor novo do mesmo ficheiro não abre dois conflitos (reimportar é idempotente).
        builder.HasIndex(x => new { x.ObservacaoId, x.HashOrigemNovo }).IsUnique();
        builder.HasIndex(x => x.Estado);
    }
}

public class IndiceVegetacaoConfiguration : IEntityTypeConfiguration<IndiceVegetacao>
{
    public void Configure(EntityTypeBuilder<IndiceVegetacao> builder)
    {
        builder.ToTable("indices_vegetacao");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.IdExterno).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Indice).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Valor).HasPrecision(8, 4);
        builder.Property(x => x.Anomalia).HasPrecision(8, 4);
        builder.Property(x => x.Provincia).HasConversion<string>().HasMaxLength(30);
        builder.Property(x => x.Fonte).HasMaxLength(30).IsRequired();
        builder.HasOne<Parcela>().WithMany().HasForeignKey(x => x.ParcelaId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => x.IdExterno).IsUnique();
        builder.HasIndex(x => new { x.ParcelaId, x.Data });
        builder.HasIndex(x => new { x.Provincia, x.Data });
    }
}

public class AreaAgricolaConfiguration : IEntityTypeConfiguration<AreaAgricola>
{
    public void Configure(EntityTypeBuilder<AreaAgricola> builder)
    {
        builder.ToTable("areas_agricolas");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.IdExterno).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Nome).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Provincia).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.UsoSolo).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Fonte).HasMaxLength(30).IsRequired();
        builder.HasIndex(x => x.IdExterno).IsUnique();
        builder.HasIndex(x => x.Provincia);
    }
}

public class TemperaturaObservadaConfiguration : IEntityTypeConfiguration<TemperaturaObservada>
{
    public void Configure(EntityTypeBuilder<TemperaturaObservada> builder)
    {
        builder.ToTable("temperaturas_observadas");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.MinimaC).HasPrecision(5, 2);
        builder.Property(x => x.MaximaC).HasPrecision(5, 2);
        builder.HasOne<EstacaoMeteorologica>().WithMany().HasForeignKey(x => x.EstacaoId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.EstacaoId, x.Data }).IsUnique();
    }
}
