using System.Globalization;
using System.Text;
using ClosedXML.Excel;
using PrevisaoFaturamento.Application.Vagas;
using PrevisaoFaturamento.Domain.Vagas;

namespace PrevisaoFaturamento.Infrastructure.Vagas;

public class VagaExcelService : IVagaExcelService
{
    private const string CorPcdHex = "#FEF08A";
    private const string CorCargaHex = "#FED7AA";

    public (List<RegistroImportadoExcel> Registros, int LinhasIgnoradas) LerPlanilha(Stream arquivoStream)
    {
        using var wb = new XLWorkbook(arquivoStream);
        var ws = wb.Worksheets.FirstOrDefault()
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

        var colLocal   = ResolverColuna(mapaColunas, ["localizacao", "pavimento", "andar", "local"], 1);
        var colSala    = ResolverColuna(mapaColunas, ["sala", "conjunto", "unidade"], 2);
        var colVaga    = ResolverColuna(mapaColunas, ["vaga", "numero", "n"], 3);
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

        if (painel.Consolidado.Count == 0)
        {
            var wsVazia = wb.Worksheets.Add("Vagas");
            wsVazia.Cell(1, 1).Value = "Nenhuma vaga cadastrada.";
        }

        foreach (var grupo in painel.Consolidado)
        {
            var nomeAba = SanitizarNomeAba(grupo.Localizacao);
            var ws = wb.Worksheets.Add(nomeAba);
            var corGrupo = XLColor.FromHtml(grupo.CorFundoHex);

            string[] cabecalhos = ["Localização", "Sala", "Empresa", "Vagas"];
            for (var col = 1; col <= cabecalhos.Length; col++)
            {
                var cell = ws.Cell(1, col);
                cell.Value = cabecalhos[col - 1];
                cell.Style.Font.FontName = "Arial";
                cell.Style.Font.FontSize = 11;
                cell.Style.Font.Bold = true;
                cell.Style.Fill.BackgroundColor = corGrupo;
                cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                cell.Style.Border.BottomBorder = XLBorderStyleValues.Medium;
            }

            for (var i = 0; i < grupo.Linhas.Count; i++)
            {
                var rowNum = i + 2;
                var linha = grupo.Linhas[i];
                string[] valores = [linha.Localizacao, linha.Sala, linha.Empresa, linha.VagasIntervalo];

                for (var col = 1; col <= valores.Length; col++)
                {
                    var cell = ws.Cell(rowNum, col);
                    cell.Value = valores[col - 1];
                    cell.Style.Font.FontName = "Arial";
                    cell.Style.Font.FontSize = 10;
                    cell.Style.Alignment.Horizontal = col == 4
                        ? XLAlignmentHorizontalValues.Center
                        : XLAlignmentHorizontalValues.Left;
                    cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                    cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                    cell.Style.Border.OutsideBorderColor = XLColor.FromHtml("#CBD5E1");

                    if (linha.Tipo == TipoVaga.PcD)
                    {
                        cell.Style.Fill.BackgroundColor = XLColor.FromHtml(CorPcdHex);
                        cell.Style.Font.Bold = true;
                    }
                    else if (linha.Tipo == TipoVaga.CargaDescarga)
                    {
                        cell.Style.Fill.BackgroundColor = XLColor.FromHtml(CorCargaHex);
                        cell.Style.Font.Bold = true;
                    }
                }
            }

            for (var col = 1; col <= 4; col++)
            {
                var maxLen = ws.Column(col)
                    .CellsUsed()
                    .Select(c => c.GetFormattedString().Length)
                    .DefaultIfEmpty(10)
                    .Max();
                ws.Column(col).Width = Math.Clamp(maxLen + 3, 12, 42);
            }

            ws.SheetView.FreezeRows(1);
        }

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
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
        if (string.IsNullOrEmpty(limpo)) limpo = "Vagas";
        return limpo.Length > 31 ? limpo[..31] : limpo;
    }
}
