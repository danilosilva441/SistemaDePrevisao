using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PrevisaoFaturamento.Domain.Escalas;

namespace PrevisaoFaturamento.Infrastructure.Escalas;

public class FuncionarioConfiguration : IEntityTypeConfiguration<Funcionario>
{
    public void Configure(EntityTypeBuilder<Funcionario> builder)
    {
        builder.ToTable("Funcionarios");
        builder.HasKey(f => f.Id);
        builder.Property(f => f.Id).ValueGeneratedNever();
        builder.Property(f => f.Nome).IsRequired().HasMaxLength(120);
        builder.Property(f => f.Cargo).IsRequired().HasMaxLength(80);
        builder.Property(f => f.DiasFolgaSemana).HasMaxLength(20);
        builder.HasIndex(f => f.UnidadeId);

        builder.HasMany(f => f.Ausencias)
            .WithOne()
            .HasForeignKey(a => a.FuncionarioId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(f => f.Ausencias).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

public class AusenciaConfiguration : IEntityTypeConfiguration<Ausencia>
{
    public void Configure(EntityTypeBuilder<Ausencia> builder)
    {
        builder.ToTable("Ausencias");
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).ValueGeneratedNever();
        builder.Property(a => a.Observacao).HasMaxLength(200);
        builder.HasIndex(a => a.FuncionarioId);
    }
}