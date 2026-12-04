using PrevisaoFaturamento.Domain.Faturamentos;
using PrevisaoFaturamento.Domain.Shared;
using PrevisaoFaturamento.Domain.Unidades;

namespace PrevisaoFaturamento.Application.Unidades;

public record LancamentoResumoDto(Guid Id, DateOnly Data, decimal Valor, string Origem);

public record PontoGraficoDiarioDto(DateOnly Data, string Label, decimal ValorDia, decimal ValorAcumulado);

public record DefinirMetaMensalRequest(int Ano, int Mes, decimal Valor);

public record UnidadeDetalhesResponse(
    Guid Id,
    string Nome,
    string? Descricao,
    string? Endereco,
    decimal MetaMensal,
    decimal TotalFaturadoMes,
    decimal ProjecaoFaturamento,
    decimal PercentualMeta,
    decimal SaldoRestante,
    decimal MediaDiariaNecessaria,
    int TotalRegistros,
    bool IsAtivo,
    IReadOnlyList<PontoGraficoDiarioDto> SerieGrafico,
    IReadOnlyList<LancamentoResumoDto> Lancamentos);

public class ObterDetalhesUnidadeUseCase
{
    private readonly IUnidadeRepository _unidadeRepo;
    private readonly IFaturamentoDiarioRepository _faturamentoRepo;

    public ObterDetalhesUnidadeUseCase(
        IUnidadeRepository unidadeRepo,
        IFaturamentoDiarioRepository faturamentoRepo)
    {
        _unidadeRepo = unidadeRepo;
        _faturamentoRepo = faturamentoRepo;
    }

    public async Task<Result<UnidadeDetalhesResponse>> ExecutarAsync(
        Guid unidadeId,
        Guid gestorId,
        int? ano = null,
        int? mes = null,
        CancellationToken ct = default)
    {
        var unidade = await _unidadeRepo.ObterPorIdAsync(unidadeId, gestorId, ct);
        if (unidade is null)
            return Result<UnidadeDetalhesResponse>.Failure("Unidade não encontrada.", TipoErro.NaoEncontrado);

        var hoje = DateOnly.FromDateTime(DateTime.Now);
        var anoAlvo = ano ?? hoje.Year;
        var mesAlvo = mes ?? hoje.Month;

        // Cada mês tem sua própria meta (se ainda não houver meta cadastrada para o mês, cai na meta base da unidade)
        var metaDoMes = unidade.ObterMetaDoMes(anoAlvo, mesAlvo);

        var diasNoMes = DateTime.DaysInMonth(anoAlvo, mesAlvo);
        var ehMesAtual = anoAlvo == hoje.Year && mesAlvo == hoje.Month;
        var diasDecorridos = ehMesAtual ? Math.Max(1, hoje.Day) : diasNoMes;
        var diasRestantes = ehMesAtual ? Math.Max(1, diasNoMes - hoje.Day + 1) : 1;

        var historico = await _faturamentoRepo.ListarPorUnidadeAsync(unidadeId, ct);

        // Filtra estritamente os faturamentos do mês/ano selecionado
        var doMes = historico
            .Where(f => f.Data.Year == anoAlvo && f.Data.Month == mesAlvo)
            .OrderBy(f => f.Data)
            .ToList();

        var totalCentavosMes = doMes
            .SelectMany(f => f.FaturamentosParciais.Where(p => p.IsAtivo))
            .Sum(p => p.Valor.Centavos);

        var totalFaturado = Dinheiro.DeCentavos(totalCentavosMes);
        var projecaoCentavos = (long)Math.Round((decimal)totalCentavosMes / diasDecorridos * diasNoMes);
        var projecao = Dinheiro.DeCentavos(projecaoCentavos);

        var percentualMeta = totalFaturado.CalcularPercentual(metaDoMes);

        var saldoRestanteCentavos = Math.Max(0, metaDoMes.Centavos - totalCentavosMes);
        var saldoRestante = Dinheiro.DeCentavos(saldoRestanteCentavos);

        var mediaNecessariaCentavos = (long)Math.Round((decimal)saldoRestanteCentavos / diasRestantes);
        var mediaNecessaria = Dinheiro.DeCentavos(mediaNecessariaCentavos);

        // Série já agrupada e acumulada para os gráficos do mês selecionado
        var serieGrafico = new List<PontoGraficoDiarioDto>();
        long acumuladoCentavos = 0;

        foreach (var dia in doMes)
        {
            var valorDiaCentavos = dia.FaturamentosParciais.Where(p => p.IsAtivo).Sum(p => p.Valor.Centavos);
            if (valorDiaCentavos == 0) continue;

            acumuladoCentavos += valorDiaCentavos;
            serieGrafico.Add(new PontoGraficoDiarioDto(
                dia.Data,
                dia.Data.ToString("dd/MM"),
                Dinheiro.DeCentavos(valorDiaCentavos).ValorReais,
                Dinheiro.DeCentavos(acumuladoCentavos).ValorReais));
        }

        // Lista de lançamentos APENAS do mês selecionado
        var lancamentos = doMes
            .OrderByDescending(f => f.Data)
            .SelectMany(f => f.FaturamentosParciais
                .Where(p => p.IsAtivo)
                .Select(p => new LancamentoResumoDto(p.Id, f.Data, p.Valor.ValorReais, p.Origem)))
            .ToList();

        var response = new UnidadeDetalhesResponse(
            unidade.Id,
            unidade.Nome,
            unidade.Descricao,
            unidade.Endereco,
            metaDoMes.ValorReais,
            totalFaturado.ValorReais,
            projecao.ValorReais,
            percentualMeta,
            saldoRestante.ValorReais,
            mediaNecessaria.ValorReais,
            lancamentos.Count,
            unidade.IsAtivo,
            serieGrafico,
            lancamentos);

        return Result<UnidadeDetalhesResponse>.Success(response);
    }

    public async Task<Result> DefinirMetaDoMesAsync(
        Guid unidadeId,
        Guid gestorId,
        DefinirMetaMensalRequest req,
        CancellationToken ct = default)
    {
        var unidade = await _unidadeRepo.ObterPorIdAsync(unidadeId, gestorId, ct);
        if (unidade is null)
            return Result.Failure("Unidade não encontrada.", TipoErro.NaoEncontrado);

        var valor = Dinheiro.DeCentavos((long)Math.Round(req.Valor * 100));
        var res = unidade.DefinirMetaDoMes(req.Ano, req.Mes, valor);
        if (res.IsFailure) return res;

        await _unidadeRepo.AtualizarAsync(unidade, ct);
        return Result.Success();
    }
}