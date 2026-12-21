using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PrevisaoFaturamento.Domain.Vagas;
using PrevisaoFaturamento.Domain.Unidades;

namespace PrevisaoFaturamento.Infrastructure.Persistence.Configurations;

public class PlanoMensalistaConfiguration : IEntityTypeConfiguration<PlanoMensalista>
{
    public void Configure(EntityTypeBuilder<PlanoMensalista> builder)
    {
        builder.ToTable("PlanosMensalistas");

        builder.HasKey(p => p.Id);

        builder.Property(p => p.Nome).IsRequired().HasMaxLength(100);
        builder.Property(p => p.ValorMensal).HasPrecision(18, 2).IsRequired();
        builder.Property(p => p.QuantidadeAtivos).IsRequired();
        builder.Property(p => p.Ativo).IsRequired();
        builder.Property(p => p.AtualizadoEm).IsRequired();

        builder.Ignore(p => p.ReceitaMensalEstimada);

        builder.HasIndex(p => new { p.UnidadeId, p.Nome });

        builder.HasOne(p => p.Unidade)
            .WithMany(u => u.PlanosMensalistas)
            .HasForeignKey(p => p.UnidadeId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
