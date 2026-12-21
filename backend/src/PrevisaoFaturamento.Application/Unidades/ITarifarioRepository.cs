using PrevisaoFaturamento.Domain.Unidades;

namespace PrevisaoFaturamento.Application.Unidades;

public interface ITarifarioRepository
{
    Task<TarifaOperacao?> ObterTarifaAsync(Guid unidadeId, CancellationToken ct = default);
    Task<List<PlanoMensalista>> ListarPlanosAsync(Guid unidadeId, CancellationToken ct = default);

    Task SalvarConfiguracaoAsync(
        Guid unidadeId,
        TarifaOperacao tarifa,
        IReadOnlyCollection<PlanoMensalista> planos,
        CancellationToken ct = default);
}
