using Microsoft.EntityFrameworkCore;
using PrevisaoFaturamento.Application.Vagas;
using PrevisaoFaturamento.Domain.Vagas;
using PrevisaoFaturamento.Infrastructure.Persistence;

namespace PrevisaoFaturamento.Infrastructure.Vagas;

public class VagaRepository : IVagaRepository
{
    private readonly AppDbContext _db;

    public VagaRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task<(bool Existe, string NomeUnidade)> ObterUnidadeDoGestorAsync(
        Guid unidadeId, Guid gestorId, CancellationToken ct = default)
    {
        var unidade = await _db.Unidades
            .AsNoTracking()
            .Where(u => u.Id == unidadeId && u.UsuarioId == gestorId)
            .Select(u => new { u.Nome })
            .FirstOrDefaultAsync(ct);

        return unidade is null ? (false, string.Empty) : (true, unidade.Nome);
    }

    public Task<List<VagaEstacionamento>> ListarPorUnidadeAsync(Guid unidadeId, CancellationToken ct = default) =>
        _db.VagasEstacionamento
            .Where(v => v.UnidadeId == unidadeId)
            .ToListAsync(ct);

    public Task<VagaEstacionamento?> ObterPorIdAsync(Guid unidadeId, Guid vagaId, CancellationToken ct = default) =>
        _db.VagasEstacionamento
            .FirstOrDefaultAsync(v => v.UnidadeId == unidadeId && v.Id == vagaId, ct);

    public Task<bool> ExisteNumeroAsync(
        Guid unidadeId, int numero, Guid? ignorarVagaId = null, CancellationToken ct = default) =>
        _db.VagasEstacionamento.AnyAsync(
            v => v.UnidadeId == unidadeId && v.Numero == numero && (!ignorarVagaId.HasValue || v.Id != ignorarVagaId.Value),
            ct);

    public Task<List<CorLocalizacaoVaga>> ListarCoresAsync(Guid unidadeId, CancellationToken ct = default) =>
        _db.CoresLocalizacoesVagas
            .AsNoTracking()
            .Where(c => c.UnidadeId == unidadeId)
            .OrderBy(c => c.OrdemExibicao)
            .ToListAsync(ct);

    public Task AdicionarVagasAsync(IEnumerable<VagaEstacionamento> vagas, CancellationToken ct = default) =>
        _db.VagasEstacionamento.AddRangeAsync(vagas, ct);

    public Task RemoverVagaAsync(VagaEstacionamento vaga, CancellationToken ct = default)
    {
        _db.VagasEstacionamento.Remove(vaga);
        return Task.CompletedTask;
    }

    public async Task SubstituirVagasDaUnidadeAsync(
        Guid unidadeId,
        IReadOnlyCollection<VagaEstacionamento> novasVagas,
        IReadOnlyCollection<CorLocalizacaoVaga> coresPadraoSeAusentes,
        CancellationToken ct = default)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(ct);

        var antigas = await _db.VagasEstacionamento
            .Where(v => v.UnidadeId == unidadeId)
            .ToListAsync(ct);

        _db.VagasEstacionamento.RemoveRange(antigas);
        await _db.SaveChangesAsync(ct);

        await _db.VagasEstacionamento.AddRangeAsync(novasVagas, ct);

        var coresExistentes = await _db.CoresLocalizacoesVagas
            .Where(c => c.UnidadeId == unidadeId)
            .Select(c => c.Localizacao)
            .ToListAsync(ct);

        var setExistentes = new HashSet<string>(coresExistentes, StringComparer.OrdinalIgnoreCase);
        var coresFaltantes = coresPadraoSeAusentes
            .Where(c => !setExistentes.Contains(c.Localizacao))
            .ToList();

        if (coresFaltantes.Count > 0)
            await _db.CoresLocalizacoesVagas.AddRangeAsync(coresFaltantes, ct);

        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    public async Task SalvarCoresAsync(
        Guid unidadeId,
        IReadOnlyCollection<CorLocalizacaoVaga> novasCores,
        CancellationToken ct = default)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(ct);

        var antigas = await _db.CoresLocalizacoesVagas
            .Where(c => c.UnidadeId == unidadeId)
            .ToListAsync(ct);

        _db.CoresLocalizacoesVagas.RemoveRange(antigas);
        await _db.SaveChangesAsync(ct);

        await _db.CoresLocalizacoesVagas.AddRangeAsync(novasCores, ct);
        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    public Task SalvarAlteracoesAsync(CancellationToken ct = default) =>
        _db.SaveChangesAsync(ct);
}
