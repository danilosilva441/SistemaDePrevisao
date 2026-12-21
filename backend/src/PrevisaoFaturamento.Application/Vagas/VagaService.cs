using System.Globalization;
using System.Text;
using PrevisaoFaturamento.Domain.Vagas;
using PrevisaoFaturamento.Domain.Unidades;

namespace PrevisaoFaturamento.Application.Vagas;

public class VagaService
{
    private static readonly Dictionary<string, (string Hex, int Ordem)> CoresPadraoTorre =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["Térreo"] = ("#D9EAD3", 1),
            ["Terreo"] = ("#D9EAD3", 1),
            ["G1"]     = ("#F4CCCC", 2),
            ["G2"]     = ("#D4E6F1", 3),
            ["G3"]     = ("#E4DFEC", 4),
            ["G4"]     = ("#FCE5CD", 5),
            ["G5"]     = ("#D0E0E3", 6)
        };

    private static readonly string[] PaletaFallback =
        ["#D9EAD3", "#F4CCCC", "#D4E6F1", "#E4DFEC", "#FCE5CD", "#D0E0E3", "#EAD1DC", "#E2EFDA"];

    private readonly IVagaRepository _repository;
    private readonly IVagaExcelService _excelService;
    private readonly IVagaPdfService _pdfService;

    public VagaService(
        IVagaRepository repository,
        IVagaExcelService excelService,
        IVagaPdfService pdfService)
    {
        _repository = repository;
        _excelService = excelService;
        _pdfService = pdfService;
    }

    public IReadOnlyList<PaletaPresetResponse> ListarPaletasProntas() =>
    [
        new("classico", "Clássico Torre", new Dictionary<string, string>
        {
            ["Térreo"] = "#D9EAD3", ["G1"] = "#F4CCCC", ["G2"] = "#D4E6F1", ["G3"] = "#E4DFEC", ["G4"] = "#FCE5CD"
        }),
        new("alto-contraste", "Alto Contraste (Leitura Rápida)", new Dictionary<string, string>
        {
            ["Térreo"] = "#BBF7D0", ["G1"] = "#FECACA", ["G2"] = "#BAE6FD", ["G3"] = "#DDD6FE", ["G4"] = "#FED7AA"
        }),
        new("corporativo", "Corporativo Azul & Ardósia", new Dictionary<string, string>
        {
            ["Térreo"] = "#DBEAFE", ["G1"] = "#E2E8F0", ["G2"] = "#CFFAFE", ["G3"] = "#E0E7FF", ["G4"] = "#F1F5F9"
        }),
        new("pastel-suave", "Pastel Suave (Impressão Econômica)", new Dictionary<string, string>
        {
            ["Térreo"] = "#ECFDF5", ["G1"] = "#FFF1F2", ["G2"] = "#F0F9FF", ["G3"] = "#F5F3FF", ["G4"] = "#FFFBEB"
        })
    ];

    public async Task<PainelVagasResponse> ObterPainelAsync(
        Guid unidadeId, Guid gestorId, string? busca = null, CancellationToken ct = default)
    {
        var nomeUnidade = await ValidarPropriedadeUnidadeAsync(unidadeId, gestorId, ct);
        var todasVagas = await _repository.ListarPorUnidadeAsync(unidadeId, ct);
        var coresSalvas = await _repository.ListarCoresAsync(unidadeId, ct);

        var vagasFiltradas = AplicarFiltroBusca(todasVagas, busca);
        var mapaCores = MontarMapaCores(todasVagas, coresSalvas);

        var consolidado = ConsolidarPorLocalizacao(vagasFiltradas, mapaCores);

        var resumo = new ResumoVagasResponse(
            TotalVagas: todasVagas.Count,
            TotalPcd: todasVagas.Count(v => v.Tipo == TipoVaga.PcD),
            TotalCargaDescarga: todasVagas.Count(v => v.Tipo == TipoVaga.CargaDescarga),
            TotalRotativas: todasVagas.Count(v => v.Tipo is TipoVaga.MensalistaRotativa or TipoVaga.VisitanteRotativa),
            TotalSalas: todasVagas.Select(v => v.Sala).Distinct(StringComparer.OrdinalIgnoreCase).Count());

        var individuais = vagasFiltradas
            .OrderBy(v => mapaCores.TryGetValue(v.Localizacao, out var c) ? c.OrdemExibicao : 999)
            .ThenBy(v => v.Numero)
            .Select(v => new VagaItemResponse(
                v.Id, v.Numero, v.Localizacao, v.Sala, v.Empresa, v.Tipo, v.AtualizadoEm))
            .ToList();

        var listaCores = mapaCores.Values
            .OrderBy(c => c.OrdemExibicao)
            .ThenBy(c => c.Localizacao, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

        return new PainelVagasResponse(unidadeId, nomeUnidade, resumo, listaCores, consolidado, individuais);
    }

    public async Task<IReadOnlyList<VagaItemResponse>> CriarVagasAsync(
        Guid unidadeId, Guid gestorId, CriarVagasRequest req, CancellationToken ct = default)
    {
        await ValidarPropriedadeUnidadeAsync(unidadeId, gestorId, ct);

        var inicio = req.NumeroInicial;
        var fim = req.NumeroFinal ?? req.NumeroInicial;

        if (fim < inicio)
            throw new ArgumentException("O número final não pode ser menor que o número inicial.");

        if (fim - inicio > 500)
            throw new ArgumentException("Limite máximo de 500 vagas por operação em lote.");

        var existentes = (await _repository.ListarPorUnidadeAsync(unidadeId, ct))
            .Select(v => v.Numero)
            .ToHashSet();

        var conflitos = Enumerable.Range(inicio, fim - inicio + 1)
            .Where(existentes.Contains)
            .ToList();

        if (conflitos.Count > 0)
            throw new InvalidOperationException(
                $"As seguintes vagas já existem nesta operação: {FormatarIntervalos(conflitos)}.");

        var novas = Enumerable.Range(inicio, fim - inicio + 1)
            .Select(num => new VagaEstacionamento(unidadeId, num, req.Localizacao, req.Sala, req.Empresa, req.Tipo))
            .ToList();

        await _repository.AdicionarVagasAsync(novas, ct);
        await _repository.SalvarAlteracoesAsync(ct);

        return novas
            .Select(v => new VagaItemResponse(v.Id, v.Numero, v.Localizacao, v.Sala, v.Empresa, v.Tipo, v.AtualizadoEm))
            .ToList();
    }

    public async Task<VagaItemResponse> AtualizarVagaAsync(
        Guid unidadeId, Guid vagaId, Guid gestorId, AtualizarVagaRequest req, CancellationToken ct = default)
    {
        await ValidarPropriedadeUnidadeAsync(unidadeId, gestorId, ct);

        var vaga = await _repository.ObterPorIdAsync(unidadeId, vagaId, ct)
            ?? throw new KeyNotFoundException("Vaga não encontrada.");

        if (await _repository.ExisteNumeroAsync(unidadeId, req.Numero, ignorarVagaId: vagaId, ct))
            throw new InvalidOperationException($"A vaga nº {req.Numero} já está cadastrada nesta operação.");

        vaga.Atualizar(req.Numero, req.Localizacao, req.Sala, req.Empresa, req.Tipo);
        await _repository.SalvarAlteracoesAsync(ct);

        return new VagaItemResponse(vaga.Id, vaga.Numero, vaga.Localizacao, vaga.Sala, vaga.Empresa, vaga.Tipo, vaga.AtualizadoEm);
    }

    public async Task<int> AtualizarLoteSalaAsync(
        Guid unidadeId, Guid gestorId, AtualizarLoteSalaRequest req, CancellationToken ct = default)
    {
        await ValidarPropriedadeUnidadeAsync(unidadeId, gestorId, ct);

        var vagas = await _repository.ListarPorUnidadeAsync(unidadeId, ct);
        var alvo = vagas.Where(v =>
            v.Localizacao.Equals(req.LocalizacaoAtual.Trim(), StringComparison.OrdinalIgnoreCase) &&
            v.Sala.Equals(req.SalaAtual.Trim(), StringComparison.OrdinalIgnoreCase) &&
            v.Empresa.Equals(req.EmpresaAtual.Trim(), StringComparison.OrdinalIgnoreCase))
            .ToList();

        if (alvo.Count == 0)
            throw new KeyNotFoundException("Nenhuma vaga encontrada para o grupo informado.");

        foreach (var vaga in alvo)
        {
            vaga.Atualizar(
                vaga.Numero,
                string.IsNullOrWhiteSpace(req.NovaLocalizacao) ? vaga.Localizacao : req.NovaLocalizacao,
                string.IsNullOrWhiteSpace(req.NovaSala) ? vaga.Sala : req.NovaSala,
                req.NovaEmpresa,
                req.NovoTipo ?? vaga.Tipo);
        }

        await _repository.SalvarAlteracoesAsync(ct);
        return alvo.Count;
    }

    public async Task RemoverVagaAsync(
        Guid unidadeId, Guid vagaId, Guid gestorId, CancellationToken ct = default)
    {
        await ValidarPropriedadeUnidadeAsync(unidadeId, gestorId, ct);

        var vaga = await _repository.ObterPorIdAsync(unidadeId, vagaId, ct)
            ?? throw new KeyNotFoundException("Vaga não encontrada.");

        await _repository.RemoverVagaAsync(vaga, ct);
        await _repository.SalvarAlteracoesAsync(ct);
    }

    public async Task SalvarPaletaCoresAsync(
        Guid unidadeId, Guid gestorId, SalvarPaletaCoresRequest req, CancellationToken ct = default)
    {
        await ValidarPropriedadeUnidadeAsync(unidadeId, gestorId, ct);

        var entidades = req.Cores
            .GroupBy(c => c.Localizacao.Trim(), StringComparer.OrdinalIgnoreCase)
            .Select(g => g.Last())
            .Select(c => new CorLocalizacaoVaga(unidadeId, c.Localizacao, c.CorFundoHex, c.OrdemExibicao))
            .ToList();

        await _repository.SalvarCoresAsync(unidadeId, entidades, ct);
    }

    public async Task<ResultadoImportacaoVagasResponse> ImportarExcelAsync(
        Guid unidadeId, Guid gestorId, Stream arquivoStream, CancellationToken ct = default)
    {
        await ValidarPropriedadeUnidadeAsync(unidadeId, gestorId, ct);

        var (registros, linhasIgnoradas) = _excelService.LerPlanilha(arquivoStream);
        if (registros.Count == 0)
            throw new ArgumentException("Nenhuma vaga válida foi encontrada na planilha enviada.");

        var unicosPorNumero = new Dictionary<int, RegistroImportadoExcel>();
        var duplicadas = 0;

        foreach (var reg in registros)
        {
            if (unicosPorNumero.ContainsKey(reg.Numero))
                duplicadas++;

            unicosPorNumero[reg.Numero] = reg;
        }

        var novasVagas = unicosPorNumero.Values
            .Select(r => new VagaEstacionamento(unidadeId, r.Numero, r.Localizacao, r.Sala, r.Empresa, r.Tipo))
            .ToList();

        var localizacoes = novasVagas
            .Select(v => v.Localizacao)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var coresPadrao = new List<CorLocalizacaoVaga>();
        var indiceFallback = 0;

        foreach (var loc in localizacoes)
        {
            var (hex, ordem) = CoresPadraoTorre.TryGetValue(loc, out var padrao)
                ? padrao
                : (PaletaFallback[indiceFallback++ % PaletaFallback.Length], 10 + indiceFallback);

            coresPadrao.Add(new CorLocalizacaoVaga(unidadeId, loc, hex, ordem));
        }

        await _repository.SubstituirVagasDaUnidadeAsync(unidadeId, novasVagas, coresPadrao, ct);

        return new ResultadoImportacaoVagasResponse(
            TotalImportadas: novasVagas.Count,
            DuplicadasIgnoradas: duplicadas,
            LinhasIgnoradas: linhasIgnoradas,
            LocalizacoesIdentificadas: localizacoes);
    }

    public async Task<(byte[] Bytes, string NomeArquivo)> ExportarPdfAsync(
        Guid unidadeId, Guid gestorId, CancellationToken ct = default)
    {
        var painel = await ObterPainelAsync(unidadeId, gestorId, busca: null, ct);
        var bytes = _pdfService.GerarPdfConsolidado(painel);
        var slug = GerarSlugArquivo(painel.NomeUnidade);
        return (bytes, $"Vagas-{slug}-{DateTime.Now:yyyyMMdd}.pdf");
    }

    public async Task<(byte[] Bytes, string NomeArquivo)> ExportarExcelAsync(
        Guid unidadeId, Guid gestorId, CancellationToken ct = default)
    {
        var painel = await ObterPainelAsync(unidadeId, gestorId, busca: null, ct);
        var bytes = _excelService.GerarPlanilhaConsolidada(painel);
        var slug = GerarSlugArquivo(painel.NomeUnidade);
        return (bytes, $"Vagas-{slug}-{DateTime.Now:yyyyMMdd}.xlsx");
    }

    // ---- Métodos internos de consolidação e ordenação ----

    private async Task<string> ValidarPropriedadeUnidadeAsync(Guid unidadeId, Guid gestorId, CancellationToken ct)
    {
        var (existe, nome) = await _repository.ObterUnidadeDoGestorAsync(unidadeId, gestorId, ct);
        if (!existe)
            throw new KeyNotFoundException("Operação não encontrada ou sem permissão de acesso.");

        return nome;
    }

    private static List<VagaEstacionamento> AplicarFiltroBusca(List<VagaEstacionamento> vagas, string? busca)
    {
        if (string.IsNullOrWhiteSpace(busca))
            return vagas;

        var termo = RemoverAcentos(busca.Trim()).ToLowerInvariant();
        return vagas.Where(v =>
            v.Numero.ToString().Contains(termo) ||
            RemoverAcentos(v.Sala).ToLowerInvariant().Contains(termo) ||
            RemoverAcentos(v.Empresa).ToLowerInvariant().Contains(termo) ||
            RemoverAcentos(v.Localizacao).ToLowerInvariant().Contains(termo))
            .ToList();
    }

    private static Dictionary<string, CorLocalizacaoResponse> MontarMapaCores(
        List<VagaEstacionamento> vagas,
        List<CorLocalizacaoVaga> coresSalvas)
    {
        var mapa = new Dictionary<string, CorLocalizacaoResponse>(StringComparer.OrdinalIgnoreCase);

        foreach (var cor in coresSalvas)
            mapa[cor.Localizacao] = new CorLocalizacaoResponse(cor.Localizacao, cor.CorFundoHex, cor.OrdemExibicao);

        var indiceFallback = 0;
        foreach (var loc in vagas.Select(v => v.Localizacao).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (mapa.ContainsKey(loc))
                continue;

            var (hex, ordem) = CoresPadraoTorre.TryGetValue(loc, out var padrao)
                ? padrao
                : (PaletaFallback[indiceFallback++ % PaletaFallback.Length], 10 + indiceFallback);

            mapa[loc] = new CorLocalizacaoResponse(loc, hex, ordem);
        }

        return mapa;
    }

    private static List<GrupoLocalizacaoResponse> ConsolidarPorLocalizacao(
        List<VagaEstacionamento> vagas,
        Dictionary<string, CorLocalizacaoResponse> mapaCores)
    {
        var gruposPorLocal = vagas
            .GroupBy(v => v.Localizacao, StringComparer.OrdinalIgnoreCase)
            .Select(gLocal =>
            {
                var nomeLocal = gLocal.First().Localizacao;
                var corInfo = mapaCores.TryGetValue(nomeLocal, out var c)
                    ? c
                    : new CorLocalizacaoResponse(nomeLocal, "#E0E0E0", 999);

                var linhas = gLocal
                    .GroupBy(v => (
                        Sala: v.Sala.Trim().ToLowerInvariant(),
                        Empresa: v.Empresa.Trim().ToLowerInvariant(),
                        v.Tipo))
                    .Select(gSala =>
                    {
                        var primeiro = gSala.First();
                        var numeros = gSala.Select(x => x.Numero).Distinct().OrderBy(n => n).ToList();

                        return new VagaConsolidadaItemResponse(
                            Localizacao: nomeLocal,
                            Sala: primeiro.Sala,
                            Empresa: primeiro.Empresa,
                            Tipo: primeiro.Tipo,
                            VagasIntervalo: FormatarIntervalos(numeros),
                            QuantidadeVagas: numeros.Count,
                            Numeros: numeros);
                    })
                    .OrderBy(l => PrioridadeTipoOrdenacao(l.Tipo))
                    .ThenBy(l => ExtrairNumeroSalaParaOrdenacao(l.Sala))
                    .ThenBy(l => l.Sala, StringComparer.CurrentCultureIgnoreCase)
                    .ThenBy(l => l.Empresa, StringComparer.CurrentCultureIgnoreCase)
                    .ToList();

                return new GrupoLocalizacaoResponse(
                    Localizacao: nomeLocal,
                    CorFundoHex: corInfo.CorFundoHex,
                    OrdemExibicao: corInfo.OrdemExibicao,
                    TotalVagas: gLocal.Count(),
                    Linhas: linhas);
            })
            .OrderBy(g => g.OrdemExibicao)
            .ThenBy(g => g.Localizacao, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

        return gruposPorLocal;
    }

    public static string FormatarIntervalos(IReadOnlyList<int> numerosOrdenados)
    {
        if (numerosOrdenados.Count == 0)
            return string.Empty;

        var intervalos = new List<string>();
        var inicio = numerosOrdenados[0];

        for (var i = 1; i < numerosOrdenados.Count; i++)
        {
            if (numerosOrdenados[i] != numerosOrdenados[i - 1] + 1)
            {
                intervalos.Add(inicio != numerosOrdenados[i - 1]
                    ? $"{inicio}-{numerosOrdenados[i - 1]}"
                    : inicio.ToString());
                inicio = numerosOrdenados[i];
            }
        }

        intervalos.Add(inicio != numerosOrdenados[^1]
            ? $"{inicio}-{numerosOrdenados[^1]}"
            : inicio.ToString());

        return string.Join(", ", intervalos);
    }

    private static int PrioridadeTipoOrdenacao(TipoVaga tipo) => tipo switch
    {
        TipoVaga.Comum => 0,
        TipoVaga.PcD => 1,
        TipoVaga.CargaDescarga => 2,
        TipoVaga.MensalistaRotativa => 3,
        TipoVaga.VisitanteRotativa => 4,
        _ => 5
    };

    private static int ExtrairNumeroSalaParaOrdenacao(string sala)
    {
        var digitos = new string(sala.TakeWhile(char.IsDigit).ToArray());
        return int.TryParse(digitos, out var n) ? n : int.MaxValue;
    }

    private static string RemoverAcentos(string texto)
    {
        var normalizado = texto.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(normalizado.Length);
        foreach (var ch in normalizado)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
                sb.Append(ch);
        }
        return sb.ToString().Normalize(NormalizationForm.FormC);
    }

    private static string GerarSlugArquivo(string texto)
    {
        var semAcentos = RemoverAcentos(texto);
        var chars = semAcentos
            .Select(c => char.IsLetterOrDigit(c) ? c : '_')
            .ToArray();
        return new string(chars).Trim('_');
    }
}
