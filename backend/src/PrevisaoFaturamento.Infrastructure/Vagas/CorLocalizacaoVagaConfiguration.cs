using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PrevisaoFaturamento.Domain.Vagas;

namespace PrevisaoFaturamento.Infrastructure.Vagas;

public class CorLocalizacaoVagaConfiguration : IEntityTypeConfiguration<CorLocalizacaoVaga>
{
    public void Configure(EntityTypeBuilder<CorLocalizacaoVaga> builder)
    {
        builder.ToTable("CoresLocalizacoesVagas");

        builder.HasKey(c => c.Id);

        builder.Property(c => c.Localizacao).IsRequired().HasMaxLength(60);
        builder.Property(c => c.CorFundoHex).IsRequired().HasMaxLength(7);
        builder.Property(c => c.OrdemExibicao).IsRequired();

        builder.HasIndex(c => new { c.UnidadeId, c.Localizacao }).IsUnique();

        builder.HasOne(c => c.Unidade)
            .WithMany(u => u.CoresLocalizacoes)
            .HasForeignKey(c => c.UnidadeId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
