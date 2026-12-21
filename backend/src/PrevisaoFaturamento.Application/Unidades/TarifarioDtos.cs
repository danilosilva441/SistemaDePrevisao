using System.ComponentModel.DataAnnotations;

namespace PrevisaoFaturamento.Application.Unidades;

public record PlanoMensalistaDto(
    Guid Id,
    string Nome,
    decimal ValorMensal,
    int QuantidadeAtivos,
    bool Ativo,
    decimal ReceitaMensalEstimada);

public record TarifaOperacaoDto(
    decimal ValorPrimeiraHora,
    decimal ValorHoraAdicional,
    decimal ValorDiaria,
    int HorasDiaria,
    int ToleranciaMinutos,
    string? Observacoes);

public record TarifarioUnidadeResponse(
    Guid UnidadeId,
    TarifaOperacaoDto? Tarifa,
    IReadOnlyList<PlanoMensalistaDto> PlanosMensalistas,
    int TotalMensalistasAtivos,
    decimal ReceitaRecorrenteMensalistas);

public record PlanoMensalistaInput(
    [Required, MaxLength(100)] string Nome,
    [Range(0.01, 100000)] decimal ValorMensal,
    [Range(0, 100000)] int QuantidadeAtivos,
    bool Ativo = true);

public record SalvarTarifarioRequest(
    [Range(0, 10000)] decimal ValorPrimeiraHora,
    [Range(0, 10000)] decimal ValorHoraAdicional,
    [Range(0, 10000)] decimal ValorDiaria,
    [Range(0, 24)] int HorasDiaria,
    [Range(0, 120)] int ToleranciaMinutos,
    [MaxLength(500)] string? Observacoes,
    IReadOnlyList<PlanoMensalistaInput> PlanosMensalistas);


public record AtualizarControleVagasRequest(bool PossuiControleVagas);

public record AnaliseTarifariaPrevisaoDto(
    decimal ReceitaRecorrenteMensalistas,
    int TotalMensalistasAtivos,
    decimal TicketMedioMensalista,
    decimal PercentualMetaPorMensalistas,
    decimal MetaRotativoMensal,
    decimal MetaDiariaRotativo,
    int? DiariasEquivalentesDiaRestante,
    int? PrimeirasHorasEquivalentesDiaRestante,
    int? TicketsDuasHorasEquivalentesDiaRestante);
