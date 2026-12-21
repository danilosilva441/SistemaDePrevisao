using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PrevisaoFaturamento.Domain.Unidades;

namespace PrevisaoFaturamento.Infrastructure.Unidades;

public class TarifaOperacaoConfiguration : IEntityTypeConfiguration<TarifaOperacao>
{
    public void Configure(EntityTypeBuilder<TarifaOperacao> builder)
    {
        builder.ToTable("TarifasOperacoes");

        builder.HasKey(t => t.Id);

        builder.Property(t => t.ValorPrimeiraHora).HasPrecision(18, 2).IsRequired();
        builder.Property(t => t.ValorHoraAdicional).HasPrecision(18, 2).IsRequired();
        builder.Property(t => t.ValorDiaria).HasPrecision(18, 2).IsRequired();
        builder.Property(t => t.HorasDiaria).IsRequired();
        builder.Property(t => t.ToleranciaMinutos).IsRequired();
        builder.Property(t => t.Observacoes).HasMaxLength(500);
        builder.Property(t => t.AtualizadoEm).IsRequired();

        builder.HasIndex(t => t.UnidadeId).IsUnique();

        builder.HasOne(t => t.Unidade)
            .WithOne(u => u.Tarifa)
            .HasForeignKey<TarifaOperacao>(t => t.UnidadeId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
