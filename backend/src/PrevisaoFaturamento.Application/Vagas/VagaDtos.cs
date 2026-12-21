using System.ComponentModel.DataAnnotations;
using PrevisaoFaturamento.Domain.Vagas;

namespace PrevisaoFaturamento.Application.Vagas;

public record VagaItemResponse(
    Guid Id,
    int Numero,
    string Localizacao,
    string Sala,
    string Empresa,
    TipoVaga Tipo,
    DateTime AtualizadoEm);

public record VagaConsolidadaItemResponse(
    string Localizacao,
    string Sala,
    string Empresa,
    TipoVaga Tipo,
    string VagasIntervalo,
    int QuantidadeVagas,
    IReadOnlyList<int> Numeros);

public record CorLocalizacaoResponse(
    string Localizacao,
    string CorFundoHex,
    int OrdemExibicao);

public record GrupoLocalizacaoResponse(
    string Localizacao,
    string CorFundoHex,
    int OrdemExibicao,
    int TotalVagas,
    IReadOnlyList<VagaConsolidadaItemResponse> Linhas);

public record ResumoVagasResponse(
    int TotalVagas,
    int TotalPcd,
    int TotalCargaDescarga,
    int TotalRotativas,
    int TotalSalas);

public record PainelVagasResponse(
    Guid UnidadeId,
    string NomeUnidade,
    ResumoVagasResponse Resumo,
    IReadOnlyList<CorLocalizacaoResponse> Cores,
    IReadOnlyList<GrupoLocalizacaoResponse> Consolidado,
    IReadOnlyList<VagaItemResponse> VagasIndividuais);

public record CriarVagasRequest(
    [Required, MaxLength(60)] string Localizacao,
    [Required, MaxLength(60)] string Sala,
    [Required, MaxLength(150)] string Empresa,
    TipoVaga Tipo,
    [Range(1, 99999)] int NumeroInicial,
    [Range(1, 99999)] int? NumeroFinal = null);

public record AtualizarVagaRequest(
    [Range(1, 99999)] int Numero,
    [Required, MaxLength(60)] string Localizacao,
    [Required, MaxLength(60)] string Sala,
    [Required, MaxLength(150)] string Empresa,
    TipoVaga Tipo);

public record AtualizarLoteSalaRequest(
    [Required, MaxLength(60)] string LocalizacaoAtual,
    [Required, MaxLength(60)] string SalaAtual,
    [Required, MaxLength(150)] string EmpresaAtual,
    [Required, MaxLength(150)] string NovaEmpresa,
    string? NovaSala = null,
    string? NovaLocalizacao = null,
    TipoVaga? NovoTipo = null);

public record SalvarCorLocalizacaoItemRequest(
    [Required, MaxLength(60)] string Localizacao,
    [Required, RegularExpression("^#[0-9A-Fa-f]{6}$")] string CorFundoHex,
    int OrdemExibicao);

public record SalvarPaletaCoresRequest(
    [Required] IReadOnlyList<SalvarCorLocalizacaoItemRequest> Cores);

public record RegistroImportadoExcel(
    string Localizacao,
    string Sala,
    int Numero,
    string Empresa,
    TipoVaga Tipo);

public record ResultadoImportacaoVagasResponse(
    int TotalImportadas,
    int DuplicadasIgnoradas,
    int LinhasIgnoradas,
    IReadOnlyList<string> LocalizacoesIdentificadas);

public record PaletaPresetResponse(
    string Codigo,
    string Nome,
    IReadOnlyDictionary<string, string> CoresPadrao);
