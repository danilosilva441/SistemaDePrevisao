using PrevisaoFaturamento.Domain.Faturamentos;
using PrevisaoFaturamento.Domain.Shared;
using PrevisaoFaturamento.Domain.Unidades;

namespace PrevisaoFaturamento.Application.Unidades;

public class CriarUnidadeUseCase
{
    private readonly IUnidadeRepository _repository;

    public CriarUnidadeUseCase(IUnidadeRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result<UnidadeResponse>> ExecutarAsync(
        Guid gestorId,
        CriarUnidadeRequest request,
        CancellationToken cancellationToken = default
    )
    {
        if (
            await _repository.NomeJaExisteAsync(
                gestorId,
                request.Nome,
                cancellationToken: cancellationToken
            )
        )
            return Result<UnidadeResponse>.Failure(
                "Você já possui uma unidade cadastrada com este nome.",
                TipoErro.Conflito
            );

        var unidadeResult = Unidade.Criar(
            gestorId,
            request.Nome,
            request.Descricao,
            request.Endereco,
            request.MetaMensal,
            request.DataInicio,
            request.DataFim
        );

        if (unidadeResult.IsFailure)
            return Result<UnidadeResponse>.Failure(unidadeResult.ErrorMessage!, TipoErro.Validacao);

        var unidade = unidadeResult.Data!;
        unidade.ConfigurarControleVagas(request.PossuiControleVagas);

        await _repository.AdicionarAsync(unidade, cancellationToken);

        return Result<UnidadeResponse>.Success(MapearParaResponse(unidade));
    }

    public static UnidadeResponse MapearParaResponse(
        Unidade u,
        Dinheiro? acumuladoMes = null,
        Dinheiro? projecaoMes = null,
        Dinheiro? metaMes = null,
        Dinheiro? mediaDiariaRealizada = null,
        string tendencia = "ESTAVEL",
        bool possuiControleVagas = false
    )
    {
        var meta = metaMes ?? u.MetaMensal;
        var acumulado = acumuladoMes ?? Dinheiro.Zero;
        var projecao = projecaoMes ?? u.ProjecaoFaturamento;
        var mediaDiaria = mediaDiariaRealizada ?? Dinheiro.Zero;
        var percentual = acumulado.CalcularPercentual(meta);
        var percentualProjetado = projecao.CalcularPercentual(meta);

        return new UnidadeResponse(
            u.Id,
            u.Nome,
            u.Descricao,
            u.Endereco,
            meta.ValorReais,
            projecao.ValorReais,
            acumulado.ValorReais,
            percentual,
            u.DataInicio,
            u.DataFim,
            u.IsAtivo,
            percentualProjetado,
            mediaDiaria.ValorReais,
            tendencia
        );
    }

}

public class ListarUnidadesUseCase
{
    private readonly IUnidadeRepository _repository;
    private readonly IFaturamentoDiarioRepository _faturamentoRepository;
    private readonly MotorPrevisaoService _motorPrevisao;

    public ListarUnidadesUseCase(
        IUnidadeRepository repository,
        IFaturamentoDiarioRepository faturamentoRepository,
        MotorPrevisaoService motorPrevisao
    )
    {
        _repository = repository;
        _faturamentoRepository = faturamentoRepository;
        _motorPrevisao = motorPrevisao;
    }

    public async Task<Result<IReadOnlyList<UnidadeResponse>>> ExecutarAsync(
        Guid gestorId,
        int? ano = null,
        int? mes = null,
        CancellationToken cancellationToken = default
    )
    {
        var hoje = DateOnly.FromDateTime(DateTime.Now);
        var anoAlvo = ano ?? hoje.Year;
        var mesAlvo = mes ?? hoje.Month;

        if (mesAlvo < 1 || mesAlvo > 12 || anoAlvo < 2000 || anoAlvo > 2100)
            return Result<IReadOnlyList<UnidadeResponse>>.Failure(
                "Competência (ano/mês) inválida.",
                TipoErro.Validacao
            );

        var unidades = await _repository.ListarPorGestorAsync(gestorId, cancellationToken);
        if (unidades.Count == 0)
            return Result<IReadOnlyList<UnidadeResponse>>.Success([]);

        var todosHistoricos = await _faturamentoRepository.ListarPorUnidadesAsync(
            unidades.Select(u => u.Id),
            cancellationToken
        );

        var historicosPorUnidade = todosHistoricos
            .GroupBy(f => f.UnidadeId)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<FaturamentoDiario>)g.ToList());

        var response = unidades
            .Select(u =>
            {
                IReadOnlyList<FaturamentoDiario> historicoUnidade =
                    historicosPorUnidade.TryGetValue(u.Id, out var lista) ? lista : [];

                var metaAtual = u.ObterMetaDoMes(anoAlvo, mesAlvo);
                var totalCentavosMes = historicoUnidade
                    .Where(f => f.Data.Year == anoAlvo && f.Data.Month == mesAlvo)
                    .SelectMany(f => f.FaturamentosParciais.Where(p => p.IsAtivo))
                    .Sum(p => p.Valor.Centavos);

                var acumulado = Dinheiro.DeCentavos(totalCentavosMes);
                var previsao = _motorPrevisao.Calcular(
                    u,
                    historicoUnidade,
                    anoAlvo,
                    mesAlvo,
                    hoje
                );

                return CriarUnidadeUseCase.MapearParaResponse(
                    u,
                    acumulado,
                    previsao.ProjecaoInteligente,
                    metaAtual,
                    previsao.MediaDiariaRealizada,
                    previsao.Tendencia
                );
            })
            .ToList();

        return Result<IReadOnlyList<UnidadeResponse>>.Success(response);
    }

    public async Task<Result<ResumoGeralResponse>> ObterResumoGeralAsync(
        Guid gestorId,
        int? ano = null,
        int? mes = null,
        CancellationToken cancellationToken = default
    )
    {
        var hoje = DateOnly.FromDateTime(DateTime.Now);
        var anoAlvo = ano ?? hoje.Year;
        var mesAlvo = mes ?? hoje.Month;

        var listagem = await ExecutarAsync(gestorId, anoAlvo, mesAlvo, cancellationToken);
        if (listagem.IsFailure)
            return Result<ResumoGeralResponse>.Failure(listagem.ErrorMessage!, listagem.TipoErro);

        var todas = listagem.Data!;
        var ativas = todas.Where(u => u.IsAtivo).ToList();

        var metaTotal = ativas.Sum(u => u.MetaMensal);
        var acumuladoTotal = ativas.Sum(u => u.FaturamentoAcumuladoMes);
        var projecaoTotal = ativas.Sum(u => u.ProjecaoFaturamento);
        var saldoRestante = Math.Max(0m, metaTotal - acumuladoTotal);
        var mediaDiariaAtual = Math.Round(ativas.Sum(u => u.MediaDiariaRealizada), 2);

        var percentualMeta = metaTotal > 0 ? Math.Round(acumuladoTotal / metaTotal * 100m, 1) : 0m;
        var percentualProjetado =
            metaTotal > 0 ? Math.Round(projecaoTotal / metaTotal * 100m, 1) : 0m;

        var classificacaoPrevisao = percentualProjetado switch
        {
            >= 95m => "ALTA",
            >= 70m => "MEDIA",
            _ => "BAIXA",
        };

        var totalDiasMes = DateTime.DaysInMonth(anoAlvo, mesAlvo);
        var ehMesAtual = anoAlvo == hoje.Year && mesAlvo == hoje.Month;
        var ehMesPassado = anoAlvo < hoje.Year || (anoAlvo == hoje.Year && mesAlvo < hoje.Month);

        var diaReferencia = ehMesAtual ? hoje.Day : ehMesPassado ? totalDiasMes : 0;
        var diasRestantesMes = ehMesAtual
            ? Math.Max(0, totalDiasMes - hoje.Day)
            : ehMesPassado
                ? 0
                : totalDiasMes;

        var rankingAtivas = ativas
            .Where(u => u.MetaMensal > 0)
            .Select(u => new OperacaoRankingDto(
                u.Id,
                u.Nome,
                u.MetaMensal,
                u.FaturamentoAcumuladoMes,
                u.ProjecaoFaturamento,
                u.PercentualAtingido,
                u.PercentualProjetado,
                u.Tendencia
            ))
            .ToList();

        // Sem repetição entre os dois quadros:
        // Melhores = projeção de 80% ou mais; Atenção = projeção abaixo de 80%
        var topOperacoes = rankingAtivas
            .Where(u => u.PercentualProjetado >= 80m)
            .OrderByDescending(u => u.PercentualProjetado)
            .ThenByDescending(u => u.PercentualAtingido)
            .Take(3)
            .ToList();

        var operacoesAtencao = rankingAtivas
            .Where(u => u.PercentualProjetado < 80m)
            .OrderBy(u => u.PercentualProjetado)
            .ThenBy(u => u.PercentualAtingido)
            .Take(3)
            .ToList();

        return Result<ResumoGeralResponse>.Success(
            new ResumoGeralResponse(
                ativas.Count,
                metaTotal,
                acumuladoTotal,
                saldoRestante,
                projecaoTotal,
                percentualMeta,
                percentualProjetado,
                anoAlvo,
                mesAlvo,
                diaReferencia,
                totalDiasMes,
                diasRestantesMes,
                todas.Count,
                mediaDiariaAtual,
                classificacaoPrevisao,
                topOperacoes,
                operacoesAtencao
            )
        );
    }
}

public class DesativarUnidadeUseCase
{
    private readonly IUnidadeRepository _repository;

    public DesativarUnidadeUseCase(IUnidadeRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result> ExecutarAsync(
        Guid id,
        Guid gestorId,
        CancellationToken cancellationToken = default
    )
    {
        var unidade = await _repository.ObterPorIdAsync(id, gestorId, cancellationToken);
        if (unidade is null)
            return Result.Failure("Unidade não encontrada.", TipoErro.NaoEncontrado);

        var desativarResult = unidade.Desativar();
        if (desativarResult.IsFailure)
            return Result.Failure(desativarResult.ErrorMessage!, TipoErro.Validacao);

        await _repository.AtualizarAsync(unidade, cancellationToken);
        return Result.Success();
    }

    public async Task<Result> ReativarAsync(
        Guid id,
        Guid gestorId,
        CancellationToken cancellationToken = default
    )
    {
        var unidade = await _repository.ObterPorIdAsync(id, gestorId, cancellationToken);
        if (unidade is null)
            return Result.Failure("Unidade não encontrada.", TipoErro.NaoEncontrado);

        if (unidade.IsAtivo)
            return Result.Failure("Esta unidade já está ativa.", TipoErro.Validacao);

        unidade.Reativar();
        await _repository.AtualizarAsync(unidade, cancellationToken);
        return Result.Success();
    }
}
