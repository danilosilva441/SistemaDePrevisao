using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PrevisaoFaturamento.Domain.Unidades;
using PrevisaoFaturamento.Domain.Shared;

namespace PrevisaoFaturamento.Infrastructure.Unidades;

public class UnidadeConfiguration : IEntityTypeConfiguration<Unidade>
{
    public void Configure(EntityTypeBuilder<Unidade> builder)
    {
        builder.ToTable("Unidades");

        builder.HasKey(u => u.Id);

        builder.Property(u => u.UsuarioId).IsRequired();

        builder.Property(u => u.Nome).IsRequired().HasMaxLength(100);

        builder.Property(u => u.Descricao).HasMaxLength(250);

        builder.Property(u => u.Endereco).HasMaxLength(200);

        // Mapeamento do Value Object Dinheiro (armazenado em centavos como long)
        builder
            .Property(u => u.MetaMensal)
            .HasConversion(
                dinheiro => dinheiro.Centavos,
                centavos => PrevisaoFaturamento.Domain.Shared.Dinheiro.DeCentavos(centavos)
            )
            .IsRequired();

        builder
            .Property(u => u.ProjecaoFaturamento)
            .HasConversion(
                dinheiro => dinheiro.Centavos,
                centavos => PrevisaoFaturamento.Domain.Shared.Dinheiro.DeCentavos(centavos)
            )
            .IsRequired();

        builder.Property(u => u.DataInicio).IsRequired();

        builder.Property(u => u.DataFim);

        builder.Property(u => u.CriadoEm).IsRequired();

        builder.Property(u => u.AtualizadoEm);

        // Índice para buscas rápidas por Gestor
        builder.HasIndex(u => u.UsuarioId);

        builder
            .HasMany(u => u.MetasMensais)
            .WithOne()
            .HasForeignKey(m => m.UnidadeId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(u => u.MetasMensais).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

public class MetaMensalUnidadeConfiguration : IEntityTypeConfiguration<MetaMensalUnidade>
{
    public void Configure(EntityTypeBuilder<MetaMensalUnidade> builder)
    {
        builder.ToTable("MetasMensaisUnidades");
        builder.HasKey(m => m.Id);
        builder.Property(m => m.Id).ValueGeneratedNever();
        builder.HasIndex(m => new { m.UnidadeId, m.Ano, m.Mes }).IsUnique();

        builder.Property(m => m.Valor)
            .HasColumnName("ValorCentavos")
            .HasConversion(
                v => v.Centavos,
                v => Dinheiro.DeCentavos(v))
            .IsRequired();
    }
}
