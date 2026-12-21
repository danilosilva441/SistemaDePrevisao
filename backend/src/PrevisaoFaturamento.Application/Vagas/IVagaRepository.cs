using PrevisaoFaturamento.Domain.Vagas;

namespace PrevisaoFaturamento.Application.Vagas;

public interface IVagaRepository
{
    Task<(bool Existe, string NomeUnidade)> ObterUnidadeDoGestorAsync(
        Guid unidadeId, Guid usuarioId, CancellationToken ct = default);

    Task<List<VagaEstacionamento>> ListarPorUnidadeAsync(
        Guid unidadeId, CancellationToken ct = default);

    Task<VagaEstacionamento?> ObterPorIdAsync(
        Guid unidadeId, Guid vagaId, CancellationToken ct = default);

    Task<bool> ExisteNumeroAsync(
        Guid unidadeId, int numero, Guid? ignorarVagaId = null, CancellationToken ct = default);

    Task<List<CorLocalizacaoVaga>> ListarCoresAsync(
        Guid unidadeId, CancellationToken ct = default);

    Task AdicionarVagasAsync(
        IEnumerable<VagaEstacionamento> vagas, CancellationToken ct = default);

    Task RemoverVagaAsync(
        VagaEstacionamento vaga, CancellationToken ct = default);

    Task SubstituirVagasDaUnidadeAsync(
        Guid unidadeId,
        IReadOnlyCollection<VagaEstacionamento> novasVagas,
        IReadOnlyCollection<CorLocalizacaoVaga> coresPadraoSeAusentes,
        CancellationToken ct = default);

    Task SalvarCoresAsync(
        Guid unidadeId,
        IReadOnlyCollection<CorLocalizacaoVaga> novasCores,
        CancellationToken ct = default);

    Task SalvarAlteracoesAsync(CancellationToken ct = default);
}
