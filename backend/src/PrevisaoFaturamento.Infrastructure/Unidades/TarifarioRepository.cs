using Microsoft.EntityFrameworkCore;
using PrevisaoFaturamento.Application.Unidades;
using PrevisaoFaturamento.Domain.Unidades;
using PrevisaoFaturamento.Infrastructure.Persistence;

namespace PrevisaoFaturamento.Infrastructure.Unidades;

public class TarifarioRepository : ITarifarioRepository
{
    private readonly AppDbContext _db;

    public TarifarioRepository(AppDbContext db)
    {
        _db = db;
    }

    public Task<TarifaOperacao?> ObterTarifaAsync(Guid unidadeId, CancellationToken ct = default) =>
        _db.TarifasOperacoes.FirstOrDefaultAsync(t => t.UnidadeId == unidadeId, ct);

    public Task<List<PlanoMensalista>> ListarPlanosAsync(Guid unidadeId, CancellationToken ct = default) =>
        _db.PlanosMensalistas
            .AsNoTracking()
            .Where(p => p.UnidadeId == unidadeId)
            .ToListAsync(ct);

    public async Task SalvarConfiguracaoAsync(
        Guid unidadeId,
        TarifaOperacao tarifa,
        IReadOnlyCollection<PlanoMensalista> planos,
        CancellationToken ct = default)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(ct);

        var existeTarifa = await _db.TarifasOperacoes
            .AnyAsync(t => t.Id == tarifa.Id, ct);

        if (!existeTarifa)
            await _db.TarifasOperacoes.AddAsync(tarifa, ct);

        var planosAntigos = await _db.PlanosMensalistas
            .Where(p => p.UnidadeId == unidadeId)
            .ToListAsync(ct);

        _db.PlanosMensalistas.RemoveRange(planosAntigos);
        await _db.SaveChangesAsync(ct);

        if (planos.Count > 0)
            await _db.PlanosMensalistas.AddRangeAsync(planos, ct);

        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }
}
