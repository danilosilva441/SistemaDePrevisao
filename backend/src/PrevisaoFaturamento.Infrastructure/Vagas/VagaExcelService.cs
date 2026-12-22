using System.Globalization;
using System.Text;
using ClosedXML.Excel;
using PrevisaoFaturamento.Application.Vagas;
using PrevisaoFaturamento.Domain.Vagas;

namespace PrevisaoFaturamento.Infrastructure.Vagas;

public class VagaExcelService : IVagaExcelService
{
    // Paleta DS SysTech (Light Blue Glass)
    private const string CorAzulMarcaHex = "#0B5FFF";
    private const string CorAzulGeloHex = "#EFF6FF";
    private const string CorAzulSuaveHex = "#DBEAFE";
    private const string CorBordaAzulHex = "#BFDBFE";
    private const string CorCabecalhoTabelaHex = "#F8FAFC";
    private const string CorBordaGradeHex = "#CBD5E1";

    // Destaques funcionais da guarita
    private const string CorPcdHex = "#FEF08A";
    private const string CorCargaHex = "#FED7AA";
    private const string CorFallbackPavimentoHex = "#E2E8F0";

    // Texto
    private const string CorTextoPrincipalHex = "#0F172A";
    private const string CorTextoSecundarioHex = "#475569";
    private const string CorTextoSuaveHex = "#64748B";

    private const string FontePadrao = "Segoe UI";

    public (List<RegistroImportadoExcel> Registros, int LinhasIgnoradas) LerPlanilha(
        Stream arquivoStream
    )
    {
        using var wb = new XLWorkbook(arquivoStream);
        var ws =
            wb.Worksheets.FirstOrDefault()
            ?? throw new ArgumentException("A planilha não possui nenhuma aba.");

        var rangeUsado = ws.RangeUsed();
        if (rangeUsado is null)
            return ([], 0);

        var primeiraLinha = rangeUsado.FirstRow();
        var mapaColunas = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        foreach (var cell in primeiraLinha.CellsUsed())
        {
            var chave = NormalizarCabecalho(cell.GetFormattedString());
            if (!string.IsNullOrEmpty(chave) && !mapaColunas.ContainsKey(chave))
                mapaColunas[chave] = cell.Address.ColumnNumber;
        }

        var colLocal = ResolverColuna(
            mapaColunas,
            ["localizacao", "pavimento", "andar", "local"],
            1
        );
        var colSala = ResolverColuna(mapaColunas, ["sala", "conjunto", "unidade"], 2);
        var colVaga = ResolverColuna(mapaColunas, ["vaga", "numero", "n"], 3);
        var colEmpresa = ResolverColuna(mapaColunas, ["empresa", "cliente", "ocupante"], 4);

        var registros = new List<RegistroImportadoExcel>();
        var ignoradas = 0;

        foreach (var row in rangeUsado.RowsUsed().Skip(1))
        {
            var wsRow = row.WorksheetRow();
            var numero = TentarLerInteiro(wsRow.Cell(colVaga));

            // Ignora linha de rodapé ("410 | Total") ou linhas sem número de vaga
            if (!numero.HasValue || numero.Value <= 0)
            {
                ignoradas++;
                continue;
            }

            var local = wsRow.Cell(colLocal).GetFormattedString().Trim();
            var sala = wsRow.Cell(colSala).GetFormattedString().Trim();
            var empresa = wsRow.Cell(colEmpresa).GetFormattedString().Trim();

            if (string.IsNullOrWhiteSpace(local))
            {
                ignoradas++;
                continue;
            }

            if (string.IsNullOrWhiteSpace(sala))
                sala = "Sem Sala";

            if (string.IsNullOrWhiteSpace(empresa))
                empresa = sala;

            var tipo = ClassificarTipoVaga(sala, empresa);
            registros.Add(new RegistroImportadoExcel(local, sala, numero.Value, empresa, tipo));
        }

        return (registros, ignoradas);
    }

    public byte[] GerarPlanilhaConsolidada(PainelVagasResponse painel)
    {
        using var wb = new XLWorkbook();
        var dataEmissao = DateTime.Now.ToString("dd/MM/yyyy 'às' HH:mm");

        var corAzulMarca = XLColor.FromHtml(CorAzulMarcaHex);
        var corAzulGelo = XLColor.FromHtml(CorAzulGeloHex);
        var corAzulSuave = XLColor.FromHtml(CorAzulSuaveHex);
        var corBordaAzul = XLColor.FromHtml(CorBordaAzulHex);
        var corCabecalhoTabela = XLColor.FromHtml(CorCabecalhoTabelaHex);
        var corBordaGrade = XLColor.FromHtml(CorBordaGradeHex);
        var corPcd = XLColor.FromHtml(CorPcdHex);
        var corCarga = XLColor.FromHtml(CorCargaHex);
        var corTextoPrincipal = XLColor.FromHtml(CorTextoPrincipalHex);
        var corTextoSecundario = XLColor.FromHtml(CorTextoSecundarioHex);
        var corTextoSuave = XLColor.FromHtml(CorTextoSuaveHex);

        if (painel.Consolidado.Count == 0)
        {
            var wsVazia = wb.Worksheets.Add("Vagas");
            wsVazia.SetTabColor(corAzulMarca);

            var aviso = wsVazia.Range(1, 1, 1, 5).Merge();
            aviso.Value = $"DS SysTech  |  Mapa de Vagas — {painel.NomeUnidade}";
            aviso.Style.Font.FontName = FontePadrao;
            aviso.Style.Font.FontSize = 12;
            aviso.Style.Font.Bold = true;
            aviso.Style.Font.FontColor = corAzulMarca;
            aviso.Style.Fill.BackgroundColor = corAzulGelo;
            aviso.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            aviso.Style.Border.BottomBorder = XLBorderStyleValues.Medium;
            aviso.Style.Border.BottomBorderColor = corAzulMarca;
            wsVazia.Row(1).Height = 28;

            var vazio = wsVazia.Range(3, 1, 3, 5).Merge();
            vazio.Value = "Nenhuma vaga cadastrada para esta operação.";
            vazio.Style.Font.FontName = FontePadrao;
            vazio.Style.Font.FontSize = 10;
            vazio.Style.Font.FontColor = corTextoSuave;
            vazio.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            wsVazia.Columns(1, 5).Width = 18;

            using var msVazio = new MemoryStream();
            wb.SaveAs(msVazio);
            return msVazio.ToArray();
        }

        var nomesAbasUsados = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var grupo in painel.Consolidado)
        {
            var nomeAba = GarantirNomeAbaUnico(
                SanitizarNomeAba(grupo.Localizacao),
                nomesAbasUsados
            );
            var ws = wb.Worksheets.Add(nomeAba);
            var corGrupo = ResolverCorHtml(grupo.CorFundoHex, CorFallbackPavimentoHex);

            ws.SetTabColor(corGrupo);
            ws.ShowGridLines = true;

            // ============================================================
            // LINHA 1: Banner DS SysTech + Título + Data de Emissão
            // ============================================================
            var tituloRange = ws.Range(1, 1, 1, 4).Merge();
            tituloRange.Value = $"DS SysTech  |  Mapa de Vagas — {painel.NomeUnidade}";
            tituloRange.Style.Font.FontName = FontePadrao;
            tituloRange.Style.Font.FontSize = 12.5;
            tituloRange.Style.Font.Bold = true;
            tituloRange.Style.Font.FontColor = corTextoPrincipal;
            tituloRange.Style.Fill.BackgroundColor = corAzulGelo;
            tituloRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
            tituloRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;

            var emissaoCell = ws.Cell(1, 5);
            emissaoCell.Value = $"Emitido em\n{dataEmissao}";
            emissaoCell.Style.Font.FontName = FontePadrao;
            emissaoCell.Style.Font.FontSize = 8;
            emissaoCell.Style.Font.FontColor = corTextoSuave;
            emissaoCell.Style.Fill.BackgroundColor = corAzulGelo;
            emissaoCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
            emissaoCell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            emissaoCell.Style.Alignment.WrapText = true;

            var faixaBanner = ws.Range(1, 1, 1, 5);
            faixaBanner.Style.Border.TopBorder = XLBorderStyleValues.Thin;
            faixaBanner.Style.Border.TopBorderColor = corBordaAzul;
            faixaBanner.Style.Border.LeftBorder = XLBorderStyleValues.Thick;
            faixaBanner.Style.Border.LeftBorderColor = corAzulMarca;
            faixaBanner.Style.Border.RightBorder = XLBorderStyleValues.Thin;
            faixaBanner.Style.Border.RightBorderColor = corBordaAzul;
            faixaBanner.Style.Border.BottomBorder = XLBorderStyleValues.Thin;
            faixaBanner.Style.Border.BottomBorderColor = corBordaAzul;
            ws.Row(1).Height = 28;

            // ============================================================
            // LINHA 2: Faixa do Pavimento + Resumo Geral
            // ============================================================
            var faixaPavimento = ws.Range(2, 1, 2, 3).Merge();
            faixaPavimento.Value = $"Pavimento: {grupo.Localizacao}  •  {grupo.TotalVagas} vaga(s)";
            faixaPavimento.Style.Font.FontName = FontePadrao;
            faixaPavimento.Style.Font.FontSize = 10;
            faixaPavimento.Style.Font.Bold = true;
            faixaPavimento.Style.Font.FontColor = corTextoPrincipal;
            faixaPavimento.Style.Fill.BackgroundColor = corGrupo;
            faixaPavimento.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
            faixaPavimento.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;

            var resumoRange = ws.Range(2, 4, 2, 5).Merge();
            resumoRange.Value =
                $"Geral: {painel.Resumo.TotalVagas}  |  PcD: {painel.Resumo.TotalPcd}  |  "
                + $"Carga: {painel.Resumo.TotalCargaDescarga}  |  Rotativas: {painel.Resumo.TotalRotativas}";
            resumoRange.Style.Font.FontName = FontePadrao;
            resumoRange.Style.Font.FontSize = 8.5;
            resumoRange.Style.Font.Bold = true;
            resumoRange.Style.Font.FontColor = corTextoSecundario;
            resumoRange.Style.Fill.BackgroundColor = corAzulSuave;
            resumoRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
            resumoRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;

            var faixaSub = ws.Range(2, 1, 2, 5);
            faixaSub.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            faixaSub.Style.Border.OutsideBorderColor = corBordaAzul;
            faixaSub.Style.Border.LeftBorder = XLBorderStyleValues.Thick;
            faixaSub.Style.Border.LeftBorderColor = corAzulMarca;
            ws.Row(2).Height = 22;

            // Linha 3: separador sutil
            ws.Row(3).Height = 6;

            // ============================================================
            // LINHA 4: Cabeçalho da Tabela
            // ============================================================
            const int linhaCabecalho = 4;
            const int linhaInicioDados = 5;

            string[] cabecalhos = ["LOCALIZAÇÃO", "SALA", "EMPRESA", "VAGAS", "QTD."];
            for (var col = 1; col <= cabecalhos.Length; col++)
            {
                var cell = ws.Cell(linhaCabecalho, col);
                cell.Value = cabecalhos[col - 1];
                cell.Style.Font.FontName = FontePadrao;
                cell.Style.Font.FontSize = 9.5;
                cell.Style.Font.Bold = true;
                cell.Style.Font.FontColor = corTextoSecundario;
                cell.Style.Fill.BackgroundColor = corCabecalhoTabela;
                cell.Style.Alignment.Horizontal =
                    col == 3
                        ? XLAlignmentHorizontalValues.Left
                        : XLAlignmentHorizontalValues.Center;
                cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                cell.Style.Border.TopBorder = XLBorderStyleValues.Thin;
                cell.Style.Border.TopBorderColor = corBordaAzul;
                cell.Style.Border.LeftBorder = XLBorderStyleValues.Thin;
                cell.Style.Border.LeftBorderColor = corBordaGrade;
                cell.Style.Border.RightBorder = XLBorderStyleValues.Thin;
                cell.Style.Border.RightBorderColor = corBordaGrade;
                cell.Style.Border.BottomBorder = XLBorderStyleValues.Medium;
                cell.Style.Border.BottomBorderColor = corAzulMarca;
            }
            ws.Row(linhaCabecalho).Height = 22;

            // ============================================================
            // LINHAS DE DADOS (com cores dinâmicas do pavimento + destaques)
            // ============================================================
            for (var i = 0; i < grupo.Linhas.Count; i++)
            {
                var rowNum = linhaInicioDados + i;
                var linha = grupo.Linhas[i];
                var destaque = linha.Tipo is TipoVaga.PcD or TipoVaga.CargaDescarga;
                var fundoLinha = linha.Tipo switch
                {
                    TipoVaga.PcD => corPcd,
                    TipoVaga.CargaDescarga => corCarga,
                    _ => corGrupo,
                };

                ws.Cell(rowNum, 1).Value = linha.Localizacao;
                ws.Cell(rowNum, 2).Value = linha.Sala;
                ws.Cell(rowNum, 3).Value = linha.Empresa;
                ws.Cell(rowNum, 4).Value = linha.VagasIntervalo;
                ws.Cell(rowNum, 5).Value = linha.QuantidadeVagas;

                for (var col = 1; col <= 5; col++)
                {
                    var cell = ws.Cell(rowNum, col);
                    cell.Style.Font.FontName = FontePadrao;
                    cell.Style.Font.FontSize = 10;
                    cell.Style.Font.FontColor = corTextoPrincipal;
                    cell.Style.Fill.BackgroundColor = fundoLinha;
                    cell.Style.Alignment.Horizontal =
                        col == 3
                            ? XLAlignmentHorizontalValues.Left
                            : XLAlignmentHorizontalValues.Center;
                    cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                    cell.Style.Alignment.WrapText = col is 3 or 4;
                    cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                    cell.Style.Border.OutsideBorderColor = corBordaGrade;

                    if (destaque || col is 2 or 4)
                        cell.Style.Font.Bold = true;
                }

                ws.Cell(rowNum, 5).Style.NumberFormat.Format = "#,##0";

                var alturaEstimada = Math.Max(
                    20,
                    (Math.Max(linha.Empresa.Length / 40, linha.VagasIntervalo.Length / 26) + 1) * 18
                );
                ws.Row(rowNum).Height = Math.Min(alturaEstimada, 48);
            }

            var ultimaLinhaDados = linhaInicioDados + grupo.Linhas.Count - 1;

            // ============================================================
            // RODAPÉ DA TABELA: Total do Pavimento (fórmula SUM)
            // ============================================================
            var linhaTotal = Math.Max(linhaInicioDados, ultimaLinhaDados + 1);
            var totalLabel = ws.Range(linhaTotal, 1, linhaTotal, 4).Merge();
            totalLabel.Value = $"Total do Pavimento ({grupo.Localizacao})";
            totalLabel.Style.Font.FontName = FontePadrao;
            totalLabel.Style.Font.FontSize = 10;
            totalLabel.Style.Font.Bold = true;
            totalLabel.Style.Font.FontColor = corTextoPrincipal;
            totalLabel.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
            totalLabel.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;

            var totalValorCell = ws.Cell(linhaTotal, 5);
            if (grupo.Linhas.Count > 0)
                totalValorCell.FormulaA1 = $"SUM(E{linhaInicioDados}:E{ultimaLinhaDados})";
            else
                totalValorCell.Value = 0;

            totalValorCell.Style.Font.FontName = FontePadrao;
            totalValorCell.Style.Font.FontSize = 10.5;
            totalValorCell.Style.Font.Bold = true;
            totalValorCell.Style.Font.FontColor = corAzulMarca;
            totalValorCell.Style.NumberFormat.Format = "#,##0";
            totalValorCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            totalValorCell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;

            var faixaTotal = ws.Range(linhaTotal, 1, linhaTotal, 5);
            faixaTotal.Style.Fill.BackgroundColor = corAzulGelo;
            faixaTotal.Style.Border.TopBorder = XLBorderStyleValues.Medium;
            faixaTotal.Style.Border.TopBorderColor = corAzulMarca;
            faixaTotal.Style.Border.BottomBorder = XLBorderStyleValues.Thin;
            faixaTotal.Style.Border.BottomBorderColor = corBordaAzul;
            faixaTotal.Style.Border.LeftBorder = XLBorderStyleValues.Thin;
            faixaTotal.Style.Border.LeftBorderColor = corBordaAzul;
            faixaTotal.Style.Border.RightBorder = XLBorderStyleValues.Thin;
            faixaTotal.Style.Border.RightBorderColor = corBordaAzul;
            ws.Row(linhaTotal).Height = 23;

            // ============================================================
            // LEGENDA + ASSINATURA DS SYSTECH
            // ============================================================
            var linhaLegenda = linhaTotal + 2;

            var legPcd = ws.Cell(linhaLegenda, 1);
            legPcd.Value = "PcD";
            legPcd.Style.Font.FontName = FontePadrao;
            legPcd.Style.Font.FontSize = 8.5;
            legPcd.Style.Font.Bold = true;
            legPcd.Style.Font.FontColor = corTextoPrincipal;
            legPcd.Style.Fill.BackgroundColor = corPcd;
            legPcd.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            legPcd.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            legPcd.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            legPcd.Style.Border.OutsideBorderColor = corBordaGrade;

            var legCarga = ws.Cell(linhaLegenda, 2);
            legCarga.Value = "Carga / Descarga";
            legCarga.Style.Font.FontName = FontePadrao;
            legCarga.Style.Font.FontSize = 8.5;
            legCarga.Style.Font.Bold = true;
            legCarga.Style.Font.FontColor = corTextoPrincipal;
            legCarga.Style.Fill.BackgroundColor = corCarga;
            legCarga.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            legCarga.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            legCarga.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            legCarga.Style.Border.OutsideBorderColor = corBordaGrade;

            var assinatura = ws.Range(linhaLegenda, 3, linhaLegenda, 5).Merge();
            assinatura.Value = "DS SysTech — Gestão Operacional e Controle de Vagas";
            assinatura.Style.Font.FontName = FontePadrao;
            assinatura.Style.Font.FontSize = 8.5;
            assinatura.Style.Font.Italic = true;
            assinatura.Style.Font.FontColor = corTextoSuave;
            assinatura.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
            assinatura.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            ws.Row(linhaLegenda).Height = 18;

            // ============================================================
            // LARGURAS, CONGELAMENTO, FILTRO E IMPRESSÃO A4
            // ============================================================
            if (grupo.Linhas.Count > 0)
                ws.Range(linhaCabecalho, 1, ultimaLinhaDados, 5).SetAutoFilter();

            AjustarLarguraColuna(ws, 1, linhaCabecalho, ultimaLinhaDados, min: 15, max: 20);
            AjustarLarguraColuna(ws, 2, linhaCabecalho, ultimaLinhaDados, min: 16, max: 24);
            AjustarLarguraColuna(ws, 3, linhaCabecalho, ultimaLinhaDados, min: 28, max: 46);
            AjustarLarguraColuna(ws, 4, linhaCabecalho, ultimaLinhaDados, min: 22, max: 34);
            ws.Column(5).Width = 14;

            ws.SheetView.FreezeRows(linhaCabecalho);

            ws.PageSetup.PaperSize = XLPaperSize.A4Paper;
            ws.PageSetup.PageOrientation = XLPageOrientation.Portrait;
            ws.PageSetup.FitToPages(1, 0);
            ws.PageSetup.SetRowsToRepeatAtTop(1, linhaCabecalho);
            ws.PageSetup.Margins.Top = 0.5;
            ws.PageSetup.Margins.Bottom = 0.5;
            ws.PageSetup.Margins.Left = 0.4;
            ws.PageSetup.Margins.Right = 0.4;
        }

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    private static void AjustarLarguraColuna(
        IXLWorksheet ws,
        int col,
        int linhaInicio,
        int linhaFim,
        double min,
        double max
    )
    {
        if (linhaFim < linhaInicio)
        {
            ws.Column(col).Width = min;
            return;
        }

        var maxLen = ws.Range(linhaInicio, col, linhaFim, col)
            .CellsUsed()
            .Select(c => c.GetFormattedString().Length)
            .DefaultIfEmpty((int)min)
            .Max();

        ws.Column(col).Width = Math.Clamp(maxLen + 4, min, max);
    }

    private static XLColor ResolverCorHtml(string? hex, string fallbackHex)
    {
        if (!string.IsNullOrWhiteSpace(hex))
        {
            try
            {
                return XLColor.FromHtml(hex.Trim());
            }
            catch
            {
                // Usa fallback caso a cor esteja malformada
            }
        }
        return XLColor.FromHtml(fallbackHex);
    }

    private static string GarantirNomeAbaUnico(string baseName, HashSet<string> usados)
    {
        if (usados.Add(baseName))
            return baseName;

        for (var i = 2; i < 100; i++)
        {
            var sufixo = $" ({i})";
            var limite = Math.Max(1, 31 - sufixo.Length);
            var candidato = (baseName.Length > limite ? baseName[..limite] : baseName) + sufixo;
            if (usados.Add(candidato))
                return candidato;
        }

        var fallback = $"Vagas_{usados.Count + 1}";
        usados.Add(fallback);
        return fallback;
    }

    private static TipoVaga ClassificarTipoVaga(string sala, string empresa)
    {
        var texto = RemoverAcentos($"{sala} {empresa}").ToLowerInvariant();

        if (texto.Contains("pcd") || texto.Contains("deficien"))
            return TipoVaga.PcD;

        if (texto.Contains("carga") || texto.Contains("descarga") || texto.Contains("logistica"))
            return TipoVaga.CargaDescarga;

        if (texto.Contains("mensalista") && texto.Contains("rotativ"))
            return TipoVaga.MensalistaRotativa;

        if (texto.Contains("visitante") && texto.Contains("rotativ"))
            return TipoVaga.VisitanteRotativa;

        return TipoVaga.Comum;
    }

    private static int ResolverColuna(Dictionary<string, int> mapa, string[] sinonimos, int padrao)
    {
        foreach (var s in sinonimos)
        {
            if (mapa.TryGetValue(s, out var col))
                return col;
        }
        return padrao;
    }

    private static string NormalizarCabecalho(string texto)
    {
        var semAcentos = RemoverAcentos(texto).ToLowerInvariant();
        return new string(semAcentos.Where(char.IsLetterOrDigit).ToArray());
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

    private static int? TentarLerInteiro(IXLCell cell)
    {
        if (cell.IsEmpty())
            return null;

        if (cell.TryGetValue<double>(out var numero))
            return (int)Math.Round(numero);

        var texto = cell.GetFormattedString().Trim();
        if (double.TryParse(texto, NumberStyles.Any, CultureInfo.InvariantCulture, out var parsed))
            return (int)Math.Round(parsed);

        return null;
    }

    private static string SanitizarNomeAba(string nome)
    {
        var invalids = new[] { '\\', '/', '*', '?', ':', '[', ']' };
        var limpo = new string(nome.Where(c => !invalids.Contains(c)).ToArray()).Trim();
        if (string.IsNullOrEmpty(limpo))
            limpo = "Vagas";
        return limpo.Length > 31 ? limpo[..31] : limpo;
    }
}
