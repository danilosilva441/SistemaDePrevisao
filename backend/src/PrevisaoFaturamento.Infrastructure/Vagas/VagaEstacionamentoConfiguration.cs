using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PrevisaoFaturamento.Domain.Vagas;

namespace PrevisaoFaturamento.Infrastructure.Vagas;

public class VagaEstacionamentoConfiguration : IEntityTypeConfiguration<VagaEstacionamento>
{
    public void Configure(EntityTypeBuilder<VagaEstacionamento> builder)
    {
        builder.ToTable("VagasEstacionamento");

        builder.HasKey(v => v.Id);

        builder.Property(v => v.Numero).IsRequired();
        builder.Property(v => v.Localizacao).IsRequired().HasMaxLength(60);
        builder.Property(v => v.Sala).IsRequired().HasMaxLength(60);
        builder.Property(v => v.Empresa).IsRequired().HasMaxLength(150);
        builder.Property(v => v.Tipo).IsRequired();
        builder.Property(v => v.AtualizadoEm).IsRequired();

        builder.HasIndex(v => new { v.UnidadeId, v.Numero }).IsUnique();
        builder.HasIndex(v => new { v.UnidadeId, v.Localizacao, v.Sala });

        builder.HasOne(v => v.Unidade)
            .WithMany(u => u.Vagas)
            .HasForeignKey(v => v.UnidadeId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
