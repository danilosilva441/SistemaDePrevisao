using Microsoft.EntityFrameworkCore;
using PrevisaoFaturamento.Domain.Faturamentos;
using PrevisaoFaturamento.Domain.Identidade;
using PrevisaoFaturamento.Domain.Shared;
using PrevisaoFaturamento.Domain.Unidades;
using PrevisaoFaturamento.Infrastructure.Persistence;

namespace PrevisaoFaturamento.Infrastructure.Faturamentos;

public class FaturamentoDiarioRepository : IFaturamentoDiarioRepository
{
    private readonly AppDbContext _context;

    public FaturamentoDiarioRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<FaturamentoDiario?> ObterPorIdAsync(
        Guid id,
        CancellationToken cancellationToken = default
    )
    {
        return await _context
            .Set<FaturamentoDiario>()
            .Include(f => f.FaturamentosParciais)
            .FirstOrDefaultAsync(f => f.Id == id, cancellationToken);
    }

    public async Task<FaturamentoDiario?> ObterPorDataAsync(
        Guid unidadeId,
        DateOnly data,
        CancellationToken cancellationToken = default
    )
    {
        return await _context
            .Set<FaturamentoDiario>()
            .Include(f => f.FaturamentosParciais)
            .FirstOrDefaultAsync(
                f => f.UnidadeId == unidadeId && f.Data == data,
                cancellationToken
            );
    }

    public async Task<IReadOnlyList<FaturamentoDiario>> ListarPorUnidadeAsync(
        Guid unidadeId,
        CancellationToken cancellationToken = default
    )
    {
        return await _context
            .Set<FaturamentoDiario>()
            .Include(f => f.FaturamentosParciais)
            .Where(f => f.UnidadeId == unidadeId)
            .OrderByDescending(f => f.Data)
            .ToListAsync(cancellationToken);
    }

    public async Task AdicionarAsync(
        FaturamentoDiario faturamento,
        CancellationToken cancellationToken = default
    )
    {
        await _context.Set<FaturamentoDiario>().AddAsync(faturamento, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task AtualizarAsync(FaturamentoDiario faturamento, CancellationToken ct = default)
    {
        if (_context.Entry(faturamento).State == EntityState.Detached)
        {
            _context.Update(faturamento);
        }

        await _context.SaveChangesAsync(ct);
    }

    public async Task<Dictionary<Guid, Dinheiro>> ObterTotaisMensaisPorUnidadesAsync(
        IEnumerable<Guid> unidadeIds,
        int ano,
        int mes,
        CancellationToken cancellationToken = default
    )
    {
        var ids = unidadeIds.ToList();
        if (ids.Count == 0)
            return new Dictionary<Guid, Dinheiro>();

        var inicioMes = new DateOnly(ano, mes, 1);
        var fimMes = inicioMes.AddMonths(1).AddDays(-1);

        var faturamentos = await _context
            .Set<FaturamentoDiario>()
            .AsNoTracking()
            .Include(f => f.FaturamentosParciais)
            .Where(f => ids.Contains(f.UnidadeId) && f.Data >= inicioMes && f.Data <= fimMes)
            .ToListAsync(cancellationToken);

        return faturamentos
            .GroupBy(f => f.UnidadeId)
            .ToDictionary(
                g => g.Key,
                g => Dinheiro.DeCentavos(g.Sum(f => f.CalcularTotalParciaisAtivos().Centavos))
            );
    }

    public async Task<IReadOnlyList<FaturamentoDiario>> ListarPorUnidadesAsync(
    IEnumerable<Guid> unidadeIds,
    CancellationToken ct = default
)
{
    var ids = unidadeIds.ToList();
    if (ids.Count == 0)
        return [];

    return await _context.FaturamentosDiarios
        .AsNoTracking()
        .Include(f => f.FaturamentosParciais)
        .Where(f => ids.Contains(f.UnidadeId))
        .ToListAsync(ct);
}

}
