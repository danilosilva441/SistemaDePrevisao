using System.Text.RegularExpressions;
using PrevisaoFaturamento.Domain.Unidades;

namespace PrevisaoFaturamento.Domain.Vagas;

public partial class CorLocalizacaoVaga
{
    public Guid Id { get; private set; }
    public Guid UnidadeId { get; private set; }
    public string Localizacao { get; private set; } = string.Empty;
    public string CorFundoHex { get; private set; } = "#E0E0E0";
    public int OrdemExibicao { get; private set; }

    public Unidade? Unidade { get; private set; }

    private CorLocalizacaoVaga() { }

    public CorLocalizacaoVaga(
        Guid unidadeId,
        string localizacao,
        string corFundoHex,
        int ordemExibicao = 0)
    {
        Id = Guid.NewGuid();
        UnidadeId = unidadeId;
        Atualizar(localizacao, corFundoHex, ordemExibicao);
    }

    public void Atualizar(string localizacao, string corFundoHex, int ordemExibicao)
    {
        if (string.IsNullOrWhiteSpace(localizacao))
            throw new ArgumentException("A localização é obrigatória.", nameof(localizacao));

        var hexNormalizado = corFundoHex.Trim().ToUpperInvariant();
        if (!RegexHex().IsMatch(hexNormalizado))
            throw new ArgumentException("A cor deve estar no formato hexadecimal #RRGGBB.", nameof(corFundoHex));

        Localizacao = localizacao.Trim();
        CorFundoHex = hexNormalizado;
        OrdemExibicao = ordemExibicao;
    }

    [GeneratedRegex("^#[0-9A-F]{6}$")]
    private static partial Regex RegexHex();
}
