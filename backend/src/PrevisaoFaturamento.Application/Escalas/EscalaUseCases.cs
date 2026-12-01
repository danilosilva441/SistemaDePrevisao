using PrevisaoFaturamento.Domain.Escalas;
using PrevisaoFaturamento.Domain.Shared;
using PrevisaoFaturamento.Domain.Unidades;

namespace PrevisaoFaturamento.Application.Escalas;

public record CriarFuncionarioRequest(
    string Nome,
    string Cargo,
    TipoEscala TipoEscala,
    TimeOnly HorarioEntrada,
    TimeOnly HorarioSaida,
    DateOnly DataInicioCiclo,
    string? DiasFolgaSemana);

public record RegistrarAusenciaRequest(
    TipoAusencia Tipo,
    DateOnly DataInicio,
    DateOnly DataFim,
    string? Observacao);

public record AusenciaResponse(Guid Id, TipoAusencia Tipo, DateOnly DataInicio, DateOnly DataFim, string? Observacao);

public record FuncionarioResponse(
    Guid Id,
    Guid UnidadeId,
    string Nome,
    string Cargo,
    TipoEscala TipoEscala,
    TimeOnly HorarioEntrada,
    TimeOnly HorarioSaida,
    DateOnly DataInicioCiclo,
    string DiasFolgaSemana,
    IReadOnlyList<AusenciaResponse> Ausencias);

public class EscalaUseCases
{
    private readonly IFuncionarioRepository _funcRepo;
    private readonly IUnidadeRepository _unidadeRepo;

    public EscalaUseCases(IFuncionarioRepository funcRepo, IUnidadeRepository unidadeRepo)
    {
        _funcRepo = funcRepo;
        _unidadeRepo = unidadeRepo;
    }

    public async Task<Result<IReadOnlyList<FuncionarioResponse>>> ListarAsync(Guid unidadeId, Guid gestorId, CancellationToken ct = default)
    {
        if (await _unidadeRepo.ObterPorIdAsync(unidadeId, gestorId, ct) is null)
            return Result<IReadOnlyList<FuncionarioResponse>>.Failure("Unidade não encontrada.", TipoErro.NaoEncontrado);

        var lista = await _funcRepo.ListarPorUnidadeAsync(unidadeId, ct);
        return Result<IReadOnlyList<FuncionarioResponse>>.Success(lista.Select(Mapear).ToList());
    }

    public async Task<Result<FuncionarioResponse>> CriarFuncionarioAsync(Guid unidadeId, Guid gestorId, CriarFuncionarioRequest req, CancellationToken ct = default)
    {
        if (await _unidadeRepo.ObterPorIdAsync(unidadeId, gestorId, ct) is null)
            return Result<FuncionarioResponse>.Failure("Unidade não encontrada.", TipoErro.NaoEncontrado);

        var res = Funcionario.Criar(unidadeId, req.Nome, req.Cargo, req.TipoEscala, req.HorarioEntrada, req.HorarioSaida, req.DataInicioCiclo, req.DiasFolgaSemana);
        if (res.IsFailure) return Result<FuncionarioResponse>.Failure(res.ErrorMessage!, TipoErro.Validacao);

        await _funcRepo.AdicionarAsync(res.Data!, ct);
        return Result<FuncionarioResponse>.Success(Mapear(res.Data!));
    }

    public async Task<Result<FuncionarioResponse>> RegistrarAusenciaAsync(Guid unidadeId, Guid funcionarioId, Guid gestorId, RegistrarAusenciaRequest req, CancellationToken ct = default)
    {
        if (await _unidadeRepo.ObterPorIdAsync(unidadeId, gestorId, ct) is null)
            return Result<FuncionarioResponse>.Failure("Unidade não encontrada.", TipoErro.NaoEncontrado);

        var func = await _funcRepo.ObterPorIdAsync(funcionarioId, ct);
        if (func is null || func.UnidadeId != unidadeId)
            return Result<FuncionarioResponse>.Failure("Funcionário não encontrado.", TipoErro.NaoEncontrado);

        var res = func.RegistrarAusencia(req.Tipo, req.DataInicio, req.DataFim, req.Observacao);
        if (res.IsFailure) return Result<FuncionarioResponse>.Failure(res.ErrorMessage!, TipoErro.Validacao);

        await _funcRepo.AtualizarAsync(func, ct);
        return Result<FuncionarioResponse>.Success(Mapear(func));
    }

    public async Task<Result<FuncionarioResponse>> LimparAusenciasAsync(
        Guid unidadeId, Guid funcionarioId, Guid gestorId, DateOnly dataInicio, DateOnly dataFim, CancellationToken ct = default)
    {
        if (await _unidadeRepo.ObterPorIdAsync(unidadeId, gestorId, ct) is null)
            return Result<FuncionarioResponse>.Failure("Unidade não encontrada.", TipoErro.NaoEncontrado);

        var func = await _funcRepo.ObterPorIdAsync(funcionarioId, ct);
        if (func is null || func.UnidadeId != unidadeId)
            return Result<FuncionarioResponse>.Failure("Funcionário não encontrado.", TipoErro.NaoEncontrado);

        func.LimparAusenciasNoPeriodo(dataInicio, dataFim);
        await _funcRepo.AtualizarAsync(func, ct);
        return Result<FuncionarioResponse>.Success(Mapear(func));
    }

    public async Task<Result> DesativarFuncionarioAsync(Guid unidadeId, Guid funcionarioId, Guid gestorId, CancellationToken ct = default)
    {
        if (await _unidadeRepo.ObterPorIdAsync(unidadeId, gestorId, ct) is null)
            return Result.Failure("Unidade não encontrada.", TipoErro.NaoEncontrado);

        var func = await _funcRepo.ObterPorIdAsync(funcionarioId, ct);
        if (func is null || func.UnidadeId != unidadeId)
            return Result.Failure("Funcionário não encontrado.", TipoErro.NaoEncontrado);

        func.Desativar();
        await _funcRepo.AtualizarAsync(func, ct);
        return Result.Success();
    }

    private static FuncionarioResponse Mapear(Funcionario f) => new(
        f.Id, f.UnidadeId, f.Nome, f.Cargo, f.TipoEscala,
        f.HorarioEntrada, f.HorarioSaida, f.DataInicioCiclo, f.DiasFolgaSemana,
        f.Ausencias.OrderByDescending(a => a.DataInicio)
            .Select(a => new AusenciaResponse(a.Id, a.Tipo, a.DataInicio, a.DataFim, a.Observacao))
            .ToList());
}