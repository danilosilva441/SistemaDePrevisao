using PrevisaoFaturamento.Domain.Shared;
using PrevisaoFaturamento.Domain.Unidades;

namespace PrevisaoFaturamento.Application.Unidades;

public class GerenciarTarifarioUseCase
{
    private readonly IUnidadeRepository _unidadeRepo;
    private readonly ITarifarioRepository _tarifarioRepo;

    public GerenciarTarifarioUseCase(
        IUnidadeRepository unidadeRepo,
        ITarifarioRepository tarifarioRepo)
    {
        _unidadeRepo = unidadeRepo;
        _tarifarioRepo = tarifarioRepo;
    }

    public async Task<Result<TarifarioUnidadeResponse>> ObterAsync(
        Guid unidadeId,
        Guid gestorId,
        CancellationToken ct = default)
    {
        var unidade = await _unidadeRepo.ObterPorIdAsync(unidadeId, gestorId, ct);
        if (unidade is null)
            return Result<TarifarioUnidadeResponse>.Failure("Unidade não encontrada.", TipoErro.NaoEncontrado);

        var tarifa = await _tarifarioRepo.ObterTarifaAsync(unidadeId, ct);
        var planos = await _tarifarioRepo.ListarPlanosAsync(unidadeId, ct);

        return Result<TarifarioUnidadeResponse>.Success(MapearResponse(unidadeId, tarifa, planos));
    }

    public async Task<Result<TarifarioUnidadeResponse>> SalvarAsync(
        Guid unidadeId,
        Guid gestorId,
        SalvarTarifarioRequest request,
        CancellationToken ct = default)
    {
        var unidade = await _unidadeRepo.ObterPorIdAsync(unidadeId, gestorId, ct);
        if (unidade is null)
            return Result<TarifarioUnidadeResponse>.Failure("Unidade não encontrada.", TipoErro.NaoEncontrado);

        try
        {
            var tarifaExistente = await _tarifarioRepo.ObterTarifaAsync(unidadeId, ct);
            TarifaOperacao tarifa;

            if (tarifaExistente is null)
            {
                tarifa = new TarifaOperacao(
                    unidadeId,
                    request.ValorPrimeiraHora,
                    request.ValorHoraAdicional,
                    request.ValorDiaria,
                    request.HorasDiaria,
                    request.ToleranciaMinutos,
                    request.Observacoes);
            }
            else
            {
                tarifaExistente.Atualizar(
                    request.ValorPrimeiraHora,
                    request.ValorHoraAdicional,
                    request.ValorDiaria,
                    request.HorasDiaria,
                    request.ToleranciaMinutos,
                    request.Observacoes);
                tarifa = tarifaExistente;
            }

            var novosPlanos = (request.PlanosMensalistas ?? [])
                .Select(p =>
                {
                    var plano = new PlanoMensalista(unidadeId, p.Nome, p.ValorMensal, p.QuantidadeAtivos);
                    if (!p.Ativo)
                        plano.Atualizar(p.Nome, p.ValorMensal, p.QuantidadeAtivos, false);
                    return plano;
                })
                .ToList();

            await _tarifarioRepo.SalvarConfiguracaoAsync(unidadeId, tarifa, novosPlanos, ct);

            return Result<TarifarioUnidadeResponse>.Success(MapearResponse(unidadeId, tarifa, novosPlanos));
        }
        catch (ArgumentException ex)
        {
            return Result<TarifarioUnidadeResponse>.Failure(ex.Message, TipoErro.Validacao);
        }
    }

    public async Task<Result> AtualizarControleVagasAsync(
        Guid unidadeId,
        Guid gestorId,
        bool possuiControleVagas,
        CancellationToken ct = default)
    {
        var unidade = await _unidadeRepo.ObterPorIdAsync(unidadeId, gestorId, ct);
        if (unidade is null)
            return Result.Failure("Unidade não encontrada.", TipoErro.NaoEncontrado);

        unidade.ConfigurarControleVagas(possuiControleVagas);
        await _unidadeRepo.AtualizarAsync(unidade, ct);
        return Result.Success();
    }

    public static TarifarioUnidadeResponse MapearResponse(
        Guid unidadeId,
        TarifaOperacao? tarifa,
        IReadOnlyList<PlanoMensalista> planos)
    {
        var tarifaDto = tarifa is null
            ? null
            : new TarifaOperacaoDto(
                tarifa.ValorPrimeiraHora,
                tarifa.ValorHoraAdicional,
                tarifa.ValorDiaria,
                tarifa.HorasDiaria,
                tarifa.ToleranciaMinutos,
                tarifa.Observacoes);

        var planosDto = planos
            .OrderByDescending(p => p.Ativo)
            .ThenByDescending(p => p.ValorMensal)
            .Select(p => new PlanoMensalistaDto(
                p.Id,
                p.Nome,
                p.ValorMensal,
                p.QuantidadeAtivos,
                p.Ativo,
                p.ReceitaMensalEstimada))
            .ToList();

        var totalAtivos = planos.Where(p => p.Ativo).Sum(p => p.QuantidadeAtivos);
        var receitaRecorrente = planos.Where(p => p.Ativo).Sum(p => p.ReceitaMensalEstimada);

        return new TarifarioUnidadeResponse(unidadeId, tarifaDto, planosDto, totalAtivos, receitaRecorrente);
    }
}
