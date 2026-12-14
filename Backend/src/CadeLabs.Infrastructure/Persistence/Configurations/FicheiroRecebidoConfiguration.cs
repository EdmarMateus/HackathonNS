using CadeLabs.Domain.Entities;
using CadeLabs.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CadeLabs.Infrastructure.Persistence.Configurations;

public class FicheiroRecebidoConfiguration : IEntityTypeConfiguration<FicheiroRecebido>
{
    public void Configure(EntityTypeBuilder<FicheiroRecebido> builder)
    {
        builder.ToTable("ficheiros_recebidos");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Hash).HasMaxLength(64).IsRequired();
        builder.Property(x => x.Nome).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Contrato).HasMaxLength(40).IsRequired();
        builder.Property(x => x.Conteudo).IsRequired();
        builder.Property(x => x.RecebidoPor).HasMaxLength(150).IsRequired();
        builder.HasIndex(x => x.Hash).IsUnique();
        // Ficheiros anteriores ao P1e ficam Restritos (não saem em exportações) até alguém decidir o contrário.
        builder.Property(x => x.UsoPermitido).HasConversion<string>().HasMaxLength(20).IsRequired()
            .HasDefaultValue(UsoPermitido.Restrito).HasSentinel(UsoPermitido.Restrito);
    }
}
