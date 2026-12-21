using PrevisaoFaturamento.Domain.Faturamentos;
using PrevisaoFaturamento.Domain.Shared;
using PrevisaoFaturamento.Domain.Unidades;

namespace PrevisaoFaturamento.Application.Unidades;

public record ResultadoPrevisao(
    Dinheiro ProjecaoInteligente,
    Dinheiro ProjecaoLinear,
    Dinheiro MediaDiariaRealizada,
    string Tendencia,
    decimal VariacaoTendenciaPercentual,
    string NivelConfianca,
    int DiasOperacionaisMes,
    int DiasOperacionaisRestantes);

public class MotorPrevisaoService
{
    private const decimal FatorDecaimentoSemanal = 0.85m;

    public ResultadoPrevisao Calcular(
        Unidade unidade,
        IReadOnlyList<FaturamentoDiario> historicoCompleto,
        int anoAlvo,
        int mesAlvo,
        DateOnly hoje)
    {
        var diasNoMes = DateTime.DaysInMonth(anoAlvo, mesAlvo);
        var diasAtivosSemana = unidade.ObterConjuntoDiasFuncionamento();
        var diasOperacionaisMes = Math.Max(1, unidade.ContarDiasOperacionais(anoAlvo, mesAlvo));

        var ehMesAtual = anoAlvo == hoje.Year && mesAlvo == hoje.Month;
        var ehMesPassado = anoAlvo < hoje.Year || (anoAlvo == hoje.Year && mesAlvo < hoje.Month);

        var diasDecorridos = ehMesAtual
            ? Math.Max(1, unidade.ContarDiasOperacionais(anoAlvo, mesAlvo, 1, hoje.Day))
            : ehMesPassado ? diasOperacionaisMes : 1;

        var diasRestantes = ehMesAtual
            ? unidade.ContarDiasOperacionais(anoAlvo, mesAlvo, hoje.Day)
            : ehMesPassado ? 0 : diasOperacionaisMes;

        // Agrupa histórico por data com valor > 0 (ignora dias vazios)
        var historicoValido = historicoCompleto
            .Select(f => new
            {
                f.Data,
                Centavos = f.FaturamentosParciais.Where(p => p.IsAtivo).Sum(p => p.Valor.Centavos)
            })
            .Where(x => x.Centavos > 0)
            .OrderBy(x => x.Data)
            .ToList();

        var totalCentavosMes = historicoValido
            .Where(x => x.Data.Year == anoAlvo && x.Data.Month == mesAlvo)
            .Sum(x => x.Centavos);

        var mediaRealizadaCentavos = (long)Math.Round((decimal)totalCentavosMes / diasDecorridos);
        var projecaoLinearCentavos = ehMesPassado
            ? totalCentavosMes
            : (long)Math.Round((decimal)totalCentavosMes / diasDecorridos * diasOperacionaisMes);

        // Nível de confiança baseado na quantidade de dias com histórico real
        var totalDiasHistorico = historicoValido.Count;
        var nivelConfianca = totalDiasHistorico switch
        {
            >= 45 => "ALTA",
            >= 14 => "MEDIA",
            _ => "BAIXA"
        };

        // Tendência: compara média dos últimos 14 dias com os 45 dias anteriores
        var (tendencia, variacaoTendencia) = CalcularTendencia(historicoValido.Select(x => (x.Data, x.Centavos)).ToList(), hoje);

        // Se for mês passado ou histórico ainda muito curto, mantém a projeção linear
        if (ehMesPassado || totalDiasHistorico < 14)
        {
            return new ResultadoPrevisao(
                Dinheiro.DeCentavos(projecaoLinearCentavos),
                Dinheiro.DeCentavos(projecaoLinearCentavos),
                Dinheiro.DeCentavos(mediaRealizadaCentavos),
                tendencia,
                variacaoTendencia,
                nivelConfianca,
                diasOperacionaisMes,
                diasRestantes);
        }

        // Perfil ponderado por recência para cada dia da semana (0=Dom..6=Sáb)
        var referencia = ehMesAtual ? hoje : new DateOnly(anoAlvo, mesAlvo, 1);
        var historicoAteRef = historicoValido.Where(x => x.Data <= referencia).ToList();

        var mediaGeralPonderada = CalcularMediaPonderada(
            historicoAteRef.Select(x => (x.Data, x.Centavos)), referencia);

        var mediaPorDiaSemana = new Dictionary<int, decimal>();
        for (var diaSem = 0; diaSem <= 6; diaSem++)
        {
            var registrosDia = historicoAteRef
                .Where(x => (int)x.Data.DayOfWeek == diaSem)
                .Select(x => (x.Data, x.Centavos))
                .ToList();

            mediaPorDiaSemana[diaSem] = registrosDia.Count >= 2
                ? CalcularMediaPonderada(registrosDia, referencia)
                : mediaGeralPonderada;
        }

        // Soma o realizado no mês + a previsão de cada dia operacional restante sem lançamento
        var datasJaLancadasMes = historicoValido
            .Where(x => x.Data.Year == anoAlvo && x.Data.Month == mesAlvo)
            .Select(x => x.Data)
            .ToHashSet();

        var diaInicialRestante = ehMesAtual ? hoje.Day : 1;
        decimal previstoRestanteCentavos = 0;

        for (var dia = diaInicialRestante; dia <= diasNoMes; dia++)
        {
            var data = new DateOnly(anoAlvo, mesAlvo, dia);
            var diaSemana = (int)data.DayOfWeek;

            if (!diasAtivosSemana.Contains(diaSemana)) continue;
            if (datasJaLancadasMes.Contains(data)) continue;

            previstoRestanteCentavos += mediaPorDiaSemana[diaSemana];
        }

        var projecaoInteligenteCentavos = totalCentavosMes + (long)Math.Round(previstoRestanteCentavos);

        return new ResultadoPrevisao(
            Dinheiro.DeCentavos(projecaoInteligenteCentavos),
            Dinheiro.DeCentavos(projecaoLinearCentavos),
            Dinheiro.DeCentavos(mediaRealizadaCentavos),
            tendencia,
            variacaoTendencia,
            nivelConfianca,
            diasOperacionaisMes,
            diasRestantes);
    }

    private static decimal CalcularMediaPonderada(
        IEnumerable<(DateOnly Data, long Centavos)> registros,
        DateOnly referencia)
    {
        decimal somaPonderada = 0;
        decimal somaPesos = 0;

        foreach (var (data, centavos) in registros)
        {
            var diasAtras = Math.Max(0, referencia.DayNumber - data.DayNumber);
            var semanasAtras = diasAtras / 7.0;
            var peso = (decimal)Math.Pow((double)FatorDecaimentoSemanal, semanasAtras);

            somaPonderada += centavos * peso;
            somaPesos += peso;
        }

        return somaPesos > 0 ? somaPonderada / somaPesos : 0;
    }

    private static (string Tendencia, decimal VariacaoPercentual) CalcularTendencia(
        IReadOnlyList<(DateOnly Data, long Centavos)> registros,
        DateOnly hoje)
    {
        var inicioRecente = hoje.AddDays(-14);
        var inicioAnterior = hoje.AddDays(-60);

        var recentes = registros.Where(r => r.Data > inicioRecente && r.Data <= hoje).ToList();
        var anteriores = registros.Where(r => r.Data >= inicioAnterior && r.Data <= inicioRecente).ToList();

        if (recentes.Count < 3 || anteriores.Count < 5)
            return ("ESTAVEL", 0m);

        var mediaRecente = (decimal)recentes.Average(r => r.Centavos);
        var mediaAnterior = (decimal)anteriores.Average(r => r.Centavos);

        if (mediaAnterior <= 0)
            return ("ESTAVEL", 0m);

        var variacao = Math.Round((mediaRecente - mediaAnterior) / mediaAnterior * 100m, 1);

        var tendencia = variacao switch
        {
            >= 5m => "SUBINDO",
            <= -5m => "CAINDO",
            _ => "ESTAVEL"
        };

        return (tendencia, variacao);
    }

        public AnaliseTarifariaPrevisaoDto? CalcularAnaliseTarifaria(
        TarifaOperacao? tarifa,
        IReadOnlyList<PlanoMensalista> planos,
        Dinheiro metaDoMes,
        Dinheiro mediaDiariaNecessaria,
        int diasOperacionaisMes)
    {
        var planosAtivos = planos.Where(p => p.Ativo && p.QuantidadeAtivos > 0).ToList();
        var temTarifaAtiva = tarifa is { ValorPrimeiraHora: > 0 } or { ValorDiaria: > 0 };

        if (!temTarifaAtiva && planosAtivos.Count == 0)
            return null;

        var receitaMensalistas = planosAtivos.Sum(p => p.ReceitaMensalEstimada);
        var totalMensalistas = planosAtivos.Sum(p => p.QuantidadeAtivos);

        var ticketMedioMensalista = totalMensalistas > 0
            ? Math.Round(receitaMensalistas / totalMensalistas, 2)
            : 0m;

        var percentualMetaMensalistas = metaDoMes.ValorReais > 0
            ? Math.Round(receitaMensalistas / metaDoMes.ValorReais * 100m, 1)
            : 0m;

        var metaRotativoMensal = Math.Max(0m, metaDoMes.ValorReais - receitaMensalistas);
        var metaDiariaRotativo = diasOperacionaisMes > 0
            ? Math.Round(metaRotativoMensal / diasOperacionaisMes, 2)
            : 0m;

        var necessarioDia = mediaDiariaNecessaria.ValorReais;

        int? diariasEq = tarifa is { ValorDiaria: > 0 }
            ? (int)Math.Ceiling(necessarioDia / tarifa.ValorDiaria)
            : null;

        int? primeirasHorasEq = tarifa is { ValorPrimeiraHora: > 0 }
            ? (int)Math.Ceiling(necessarioDia / tarifa.ValorPrimeiraHora)
            : null;

        int? ticketsDuasHorasEq = tarifa is { ValorPrimeiraHora: > 0, ValorHoraAdicional: > 0 }
            ? (int)Math.Ceiling(necessarioDia / (tarifa.ValorPrimeiraHora + tarifa.ValorHoraAdicional))
            : null;

        return new AnaliseTarifariaPrevisaoDto(
            ReceitaRecorrenteMensalistas: receitaMensalistas,
            TotalMensalistasAtivos: totalMensalistas,
            TicketMedioMensalista: ticketMedioMensalista,
            PercentualMetaPorMensalistas: percentualMetaMensalistas,
            MetaRotativoMensal: metaRotativoMensal,
            MetaDiariaRotativo: metaDiariaRotativo,
            DiariasEquivalentesDiaRestante: diariasEq,
            PrimeirasHorasEquivalentesDiaRestante: primeirasHorasEq,
            TicketsDuasHorasEquivalentesDiaRestante: ticketsDuasHorasEq);
    }


}