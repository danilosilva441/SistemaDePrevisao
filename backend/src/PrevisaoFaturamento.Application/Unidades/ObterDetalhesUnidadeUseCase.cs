using PrevisaoFaturamento.Domain.Faturamentos;
using PrevisaoFaturamento.Domain.Shared;
using PrevisaoFaturamento.Domain.Unidades;

namespace PrevisaoFaturamento.Application.Unidades;

public record LancamentoResumoDto(Guid Id, DateOnly Data, decimal Valor, string Origem);

public record PontoGraficoDiarioDto(DateOnly Data, string Label, decimal ValorDia, decimal ValorAcumulado);

public record DefinirMetaMensalRequest(int Ano, int Mes, decimal Valor);

public record AtualizarFuncionamentoRequest(
    string DiasFuncionamento,
    TimeOnly HorarioAbertura,
    TimeOnly HorarioFechamento);

public record UnidadeDetalhesResponse(
    Guid Id,
    string Nome,
    string? Descricao,
    string? Endereco,
    string DiasFuncionamento,
    TimeOnly HorarioAbertura,
    TimeOnly HorarioFechamento,
    int DiasOperacionaisMes,
    int DiasOperacionaisRestantes,
    decimal MetaMensal,
    decimal TotalFaturadoMes,
    decimal ProjecaoFaturamento,
    decimal ProjecaoLinear,
    decimal PercentualMeta,
    decimal PercentualProjetado,
    decimal SaldoRestante,
    decimal MediaDiariaRealizada,
    decimal MediaDiariaNecessaria,
    string Tendencia,
    decimal VariacaoTendenciaPercentual,
    string NivelConfiancaPrevisao,
    decimal TotalFaturadoMesAnterior,
    decimal? VariacaoMesAnteriorPercentual,
    bool ComparativoMesAnteriorParcial,
    int TotalRegistros,
    bool IsAtivo,
    IReadOnlyList<PontoGraficoDiarioDto> SerieGrafico,
    IReadOnlyList<LancamentoResumoDto> Lancamentos,
    bool PossuiControleVagas,
    TarifaOperacaoDto? Tarifa,
    IReadOnlyList<PlanoMensalistaDto> PlanosMensalistas,
    AnaliseTarifariaPrevisaoDto? AnaliseTarifaria);



public class ObterDetalhesUnidadeUseCase
{
    private readonly IUnidadeRepository _unidadeRepo;
    private readonly IFaturamentoDiarioRepository _faturamentoRepo;
    private readonly MotorPrevisaoService _motorPrevisao;
    private readonly ITarifarioRepository _tarifarioRepo;

    public ObterDetalhesUnidadeUseCase(
        IUnidadeRepository unidadeRepo,
        IFaturamentoDiarioRepository faturamentoRepo,
        MotorPrevisaoService motorPrevisao,
        ITarifarioRepository tarifarioRepo)
    {
        _unidadeRepo = unidadeRepo;
        _faturamentoRepo = faturamentoRepo;
        _motorPrevisao = motorPrevisao;
        _tarifarioRepo = tarifarioRepo;
        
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

        var metaDoMes = unidade.ObterMetaDoMes(anoAlvo, mesAlvo);
        var historico = await _faturamentoRepo.ListarPorUnidadeAsync(unidadeId, ct);

        var doMes = historico
            .Where(f => f.Data.Year == anoAlvo && f.Data.Month == mesAlvo)
            .OrderBy(f => f.Data)
            .ToList();

        var totalCentavosMes = doMes
            .SelectMany(f => f.FaturamentosParciais.Where(p => p.IsAtivo))
            .Sum(p => p.Valor.Centavos);

        var totalFaturado = Dinheiro.DeCentavos(totalCentavosMes);

                // Comparativo com o mês anterior (mesmo recorte de dias se for o mês atual em andamento)
        var ehMesAtual = anoAlvo == hoje.Year && mesAlvo == hoje.Month;
        var mesAnteriorRef = new DateOnly(anoAlvo, mesAlvo, 1).AddMonths(-1);
        var diasNoMesAnterior = DateTime.DaysInMonth(mesAnteriorRef.Year, mesAnteriorRef.Month);
        var diaLimiteComparativo = ehMesAtual
            ? Math.Min(hoje.Day, diasNoMesAnterior)
            : diasNoMesAnterior;

        var totalCentavosMesAnterior = historico
            .Where(f =>
                f.Data.Year == mesAnteriorRef.Year
                && f.Data.Month == mesAnteriorRef.Month
                && f.Data.Day <= diaLimiteComparativo
            )
            .SelectMany(f => f.FaturamentosParciais.Where(p => p.IsAtivo))
            .Sum(p => p.Valor.Centavos);

        var totalFaturadoMesAnterior = Dinheiro.DeCentavos(totalCentavosMesAnterior);

        decimal? variacaoMesAnteriorPercentual = totalCentavosMesAnterior > 0
            ? Math.Round(
                (decimal)(totalCentavosMes - totalCentavosMesAnterior) / totalCentavosMesAnterior * 100m,
                1
            )
            : null;


        var previsao = _motorPrevisao.Calcular(unidade, historico, anoAlvo, mesAlvo, hoje);

        var percentualMeta = totalFaturado.CalcularPercentual(metaDoMes);
        var percentualProjetado = previsao.ProjecaoInteligente.CalcularPercentual(metaDoMes);

        var saldoRestanteCentavos = Math.Max(0, metaDoMes.Centavos - totalCentavosMes);
        var saldoRestante = Dinheiro.DeCentavos(saldoRestanteCentavos);

        var mediaNecessariaCentavos = previsao.DiasOperacionaisRestantes > 0
            ? (long)Math.Round((decimal)saldoRestanteCentavos / previsao.DiasOperacionaisRestantes)
            : 0;
        var mediaNecessaria = Dinheiro.DeCentavos(mediaNecessariaCentavos);
        var tarifa = await _tarifarioRepo.ObterTarifaAsync(unidadeId, ct);
var planos = await _tarifarioRepo.ListarPlanosAsync(unidadeId, ct);
var tarifarioMapeado = GerenciarTarifarioUseCase.MapearResponse(unidadeId, tarifa, planos);

var analiseTarifaria = _motorPrevisao.CalcularAnaliseTarifaria(
    tarifa,
    planos,
    metaDoMes,
    mediaNecessaria,
    previsao.DiasOperacionaisMes);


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
            unidade.DiasFuncionamento,
            unidade.HorarioAbertura,
            unidade.HorarioFechamento,
            previsao.DiasOperacionaisMes,
            previsao.DiasOperacionaisRestantes,
            metaDoMes.ValorReais,
            totalFaturado.ValorReais,
            previsao.ProjecaoInteligente.ValorReais,
            previsao.ProjecaoLinear.ValorReais,
            percentualMeta,
            percentualProjetado,
            saldoRestante.ValorReais,
            previsao.MediaDiariaRealizada.ValorReais,
            mediaNecessaria.ValorReais,
            previsao.Tendencia,
            previsao.VariacaoTendenciaPercentual,
            previsao.NivelConfianca,
            totalFaturadoMesAnterior.ValorReais,
            variacaoMesAnteriorPercentual,
            ehMesAtual,
            

            lancamentos.Count,
            unidade.IsAtivo,
            serieGrafico,
            lancamentos,
            unidade.PossuiControleVagas,
tarifarioMapeado.Tarifa,
tarifarioMapeado.PlanosMensalistas,
analiseTarifaria
);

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

    public async Task<Result> AtualizarFuncionamentoAsync(
        Guid unidadeId,
        Guid gestorId,
        AtualizarFuncionamentoRequest req,
        CancellationToken ct = default)
    {
        var unidade = await _unidadeRepo.ObterPorIdAsync(unidadeId, gestorId, ct);
        if (unidade is null)
            return Result.Failure("Unidade não encontrada.", TipoErro.NaoEncontrado);

        var res = unidade.AtualizarFuncionamento(req.DiasFuncionamento, req.HorarioAbertura, req.HorarioFechamento);
        if (res.IsFailure) return res;

        await _unidadeRepo.AtualizarAsync(unidade, ct);
        return Result.Success();
    }

}