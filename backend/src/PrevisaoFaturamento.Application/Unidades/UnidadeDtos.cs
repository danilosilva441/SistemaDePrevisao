namespace PrevisaoFaturamento.Application.Unidades;

public record CriarUnidadeRequest(
    string Nome,
    string? Descricao,
    string? Endereco,
    decimal MetaMensal,
    DateOnly? DataInicio,
    DateOnly? DataFim,
    bool PossuiControleVagas = false);

public record AtualizarUnidadeRequest(
    string Nome, 
    string? Descricao, 
    string? Endereco, 
    decimal MetaMensal, 
    DateOnly DataInicio, 
    DateOnly? DataFim);

public record UnidadeResponse(
    Guid Id,
    string Nome,
    string? Descricao,
    string? Endereco,
    decimal MetaMensal,
    decimal ProjecaoFaturamento,
    decimal FaturamentoAcumuladoMes,
    decimal PercentualAtingido,
    DateOnly DataInicio,
    DateOnly? DataFim,
    bool IsAtivo,
    decimal PercentualProjetado,
    decimal MediaDiariaRealizada,
    string Tendencia,
    bool PossuiControleVagas = false
);


public record OperacaoRankingDto(
    Guid Id,
    string Nome,
    decimal MetaMensal,
    decimal FaturamentoAcumuladoMes,
    decimal ProjecaoFaturamento,
    decimal PercentualAtingido,
    decimal PercentualProjetado,
    string Tendencia
);

public record ResumoGeralResponse(
    int TotalOperacoesAtivas,
    decimal MetaTotalMes,
    decimal AcumuladoTotalMes,
    decimal SaldoRestanteTotal,
    decimal ProjecaoTotalMes,
    decimal PercentualMetaGeral,
    decimal PercentualProjetadoGeral,
    int Ano,
    int Mes,
    int DiaReferencia,
    int TotalDiasMes,
    int DiasRestantesMes,
    int TotalOperacoes,
    decimal MediaDiariaAtual,
    string ClassificacaoPrevisao,
    IReadOnlyList<OperacaoRankingDto> TopOperacoes,
    IReadOnlyList<OperacaoRankingDto> OperacoesAtencao
);
