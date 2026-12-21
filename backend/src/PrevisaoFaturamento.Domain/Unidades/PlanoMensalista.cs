namespace PrevisaoFaturamento.Domain.Unidades;

public class PlanoMensalista
{
    public Guid Id { get; private set; }
    public Guid UnidadeId { get; private set; }
    public string Nome { get; private set; } = string.Empty;
    public decimal ValorMensal { get; private set; }
    public int QuantidadeAtivos { get; private set; }
    public bool Ativo { get; private set; } = true;
    public DateTime AtualizadoEm { get; private set; }

    public Unidade? Unidade { get; private set; }

    public decimal ReceitaMensalEstimada => Ativo ? ValorMensal * QuantidadeAtivos : 0m;

    private PlanoMensalista() { }

    public PlanoMensalista(
        Guid unidadeId,
        string nome,
        decimal valorMensal,
        int quantidadeAtivos)
    {
        Id = Guid.NewGuid();
        UnidadeId = unidadeId;
        Atualizar(nome, valorMensal, quantidadeAtivos, true);
    }

    public void Atualizar(string nome, decimal valorMensal, int quantidadeAtivos, bool ativo)
    {
        if (string.IsNullOrWhiteSpace(nome))
            throw new ArgumentException("O nome do plano é obrigatório.", nameof(nome));

        if (valorMensal <= 0)
            throw new ArgumentException("O valor mensal deve ser maior que zero.", nameof(valorMensal));

        if (quantidadeAtivos < 0)
            throw new ArgumentException("A quantidade de mensalistas não pode ser negativa.", nameof(quantidadeAtivos));

        Nome = nome.Trim();
        ValorMensal = decimal.Round(valorMensal, 2);
        QuantidadeAtivos = quantidadeAtivos;
        Ativo = ativo;
        AtualizadoEm = DateTime.UtcNow;
    }
}
