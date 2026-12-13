using System.Globalization;
using System.Text;
using PrevisaoFaturamento.Application.Unidades;

namespace PrevisaoFaturamento.Api.Infra;

public static class RelatorioCsvService
{
    private static readonly CultureInfo PtBr = new("pt-BR");

    public static byte[] GerarCsvMensal(UnidadeDetalhesResponse detalhes, int ano, int mes)
    {
        var sb = new StringBuilder();

        // Bloco de Resumo Financeiro
        sb.AppendLine("RESUMO DA OPERAÇÃO;");
        sb.AppendLine($"Operação;{EscaparTexto(detalhes.Nome)}");
        sb.AppendLine($"Competência;{mes:00}/{ano}");
        sb.AppendLine($"Gerado em;{DateTime.Now:dd/MM/yyyy HH:mm}");
        sb.AppendLine($"Meta Mensal (R$);{FormatarDecimal(detalhes.MetaMensal)}");
        sb.AppendLine($"Total Faturado (R$);{FormatarDecimal(detalhes.TotalFaturadoMes)}");
                var textoVariacao = detalhes.VariacaoMesAnteriorPercentual.HasValue
            ? $"{(detalhes.VariacaoMesAnteriorPercentual.Value > 0 ? "+" : "")}{FormatarDecimal(detalhes.VariacaoMesAnteriorPercentual.Value)}%"
            : "Sem base anterior";

        sb.AppendLine($"Faturado Mês Anterior (R$);{FormatarDecimal(detalhes.TotalFaturadoMesAnterior)}");
        sb.AppendLine($"Variação vs. Mês Anterior;{textoVariacao}");

        sb.AppendLine($"Saldo Restante (R$);{FormatarDecimal(detalhes.SaldoRestante)}");
        sb.AppendLine($"Meta Atingida (%);{FormatarDecimal(detalhes.PercentualMeta)}");
        sb.AppendLine($"Projeção Fim do Mês (R$);{FormatarDecimal(detalhes.ProjecaoFaturamento)}");
        sb.AppendLine($"Projeção (% da Meta);{FormatarDecimal(detalhes.PercentualProjetado)}");
        sb.AppendLine($"Média Diária Realizada (R$);{FormatarDecimal(detalhes.MediaDiariaRealizada)}");
        sb.AppendLine($"Média Diária Necessária (R$);{FormatarDecimal(detalhes.MediaDiariaNecessaria)}");
        sb.AppendLine($"Dias Operacionais Restantes;{detalhes.DiasOperacionaisRestantes}");
        sb.AppendLine($"Tendência;{EscaparTexto(detalhes.Tendencia)}");
        sb.AppendLine($"Confiança da Previsão;{EscaparTexto(detalhes.NivelConfiancaPrevisao)}");
        sb.AppendLine();

        // Tabela de Lançamentos do Mês (em ordem cronológica)
        sb.AppendLine("Data;Valor (R$);Origem");

        foreach (var item in detalhes.Lancamentos.OrderBy(l => l.Data))
        {
            sb.AppendLine(
                $"{item.Data:dd/MM/yyyy};{FormatarDecimal(item.Valor)};{EscaparTexto(item.Origem)}"
            );
        }

        sb.AppendLine($"TOTAL;{FormatarDecimal(detalhes.TotalFaturadoMes)};");

        // UTF-8 com BOM para o Excel reconhecer acentos automaticamente
        var bom = Encoding.UTF8.GetPreamble();
        var conteudo = Encoding.UTF8.GetBytes(sb.ToString());
        var resultado = new byte[bom.Length + conteudo.Length];

        Buffer.BlockCopy(bom, 0, resultado, 0, bom.Length);
        Buffer.BlockCopy(conteudo, 0, resultado, bom.Length, conteudo.Length);

        return resultado;
    }

    private static string FormatarDecimal(decimal valor) => valor.ToString("N2", PtBr);

    private static string EscaparTexto(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
            return string.Empty;

        var limpo = texto.Replace("\r", " ").Replace("\n", " ").Trim();

        // Proteção contra CSV Injection (fórmulas no Excel)
        if (limpo[0] is '=' or '+' or '-' or '@' or '\t')
            limpo = "'" + limpo;

        if (limpo.Contains(';') || limpo.Contains('"'))
            return $"\"{limpo.Replace("\"", "\"\"")}\"";

        return limpo;
    }
}
