using Microsoft.EntityFrameworkCore;
using PrevisaoFaturamento.Domain.Escalas;
using PrevisaoFaturamento.Infrastructure.Persistence;

namespace PrevisaoFaturamento.Infrastructure.Escalas;

public class FuncionarioRepository : IFuncionarioRepository
{
    private readonly AppDbContext _context;

    public FuncionarioRepository(AppDbContext context) => _context = context;

    public async Task<Funcionario?> ObterPorIdAsync(Guid id, CancellationToken ct = default)
        => await _context.Set<Funcionario>()
            .Include(f => f.Ausencias)
            .FirstOrDefaultAsync(f => f.Id == id, ct);

    public async Task<IReadOnlyList<Funcionario>> ListarPorUnidadeAsync(Guid unidadeId, CancellationToken ct = default)
        => await _context.Set<Funcionario>()
            .Include(f => f.Ausencias)
            .Where(f => f.UnidadeId == unidadeId && f.IsAtivo)
            .OrderBy(f => f.Nome)
            .ToListAsync(ct);

    public async Task AdicionarAsync(Funcionario funcionario, CancellationToken ct = default)
    {
        await _context.Set<Funcionario>().AddAsync(funcionario, ct);
        await _context.SaveChangesAsync(ct);
    }

    public async Task AtualizarAsync(Funcionario funcionario, CancellationToken ct = default)
    {
        await _context.SaveChangesAsync(ct);
    }
}