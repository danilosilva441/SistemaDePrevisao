namespace PrevisaoFaturamento.Domain.Escalas;

public interface IFuncionarioRepository
{
    Task<Funcionario?> ObterPorIdAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<Funcionario>> ListarPorUnidadeAsync(Guid unidadeId, CancellationToken ct = default);
    Task AdicionarAsync(Funcionario funcionario, CancellationToken ct = default);
    Task AtualizarAsync(Funcionario funcionario, CancellationToken ct = default);
}