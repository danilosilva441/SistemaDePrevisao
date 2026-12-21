namespace PrevisaoFaturamento.Domain.Unidades;

public class TarifaOperacao
{
    public Guid Id { get; private set; }
    public Guid UnidadeId { get; private set; }
    public decimal ValorPrimeiraHora { get; private set; }
    public decimal ValorHoraAdicional { get; private set; }
    public decimal ValorDiaria { get; private set; }
    public int HorasDiaria { get; private set; }
    public int ToleranciaMinutos { get; private set; }
    public string? Observacoes { get; private set; }
    public DateTime AtualizadoEm { get; private set; }

    public Unidade? Unidade { get; private set; }

    private TarifaOperacao() { }

    public TarifaOperacao(
        Guid unidadeId,
        decimal valorPrimeiraHora,
        decimal valorHoraAdicional,
        decimal valorDiaria,
        int horasDiaria = 12,
        int toleranciaMinutos = 15,
        string? observacoes = null)
    {
        Id = Guid.NewGuid();
        UnidadeId = unidadeId;
        Atualizar(valorPrimeiraHora, valorHoraAdicional, valorDiaria, horasDiaria, toleranciaMinutos, observacoes);
    }

    public void Atualizar(
        decimal valorPrimeiraHora,
        decimal valorHoraAdicional,
        decimal valorDiaria,
        int horasDiaria,
        int toleranciaMinutos,
        string? observacoes)
    {
        if (valorPrimeiraHora < 0)
            throw new ArgumentException("Valor da primeira hora não pode ser negativo.", nameof(valorPrimeiraHora));

        if (valorHoraAdicional < 0)
            throw new ArgumentException("Valor da hora adicional não pode ser negativo.", nameof(valorHoraAdicional));

        if (valorPrimeiraHora == 0 && valorHoraAdicional > 0)
            throw new ArgumentException("Informe o valor da 1ª hora para cobrar hora adicional.", nameof(valorPrimeiraHora));

        if (valorDiaria < 0)
            throw new ArgumentException("Valor da diária não pode ser negativo.", nameof(valorDiaria));

        if (valorDiaria > 0 && (horasDiaria < 1 || horasDiaria > 24))
            throw new ArgumentException("Informe entre 1 e 24 horas quando a operação possuir cobrança de diária.", nameof(horasDiaria));

        if (toleranciaMinutos < 0 || toleranciaMinutos > 120)
            throw new ArgumentException("A tolerância deve estar entre 0 e 120 minutos.", nameof(toleranciaMinutos));

        ValorPrimeiraHora = decimal.Round(valorPrimeiraHora, 2);
        ValorHoraAdicional = decimal.Round(valorHoraAdicional, 2);
        ValorDiaria = decimal.Round(valorDiaria, 2);
        HorasDiaria = ValorDiaria > 0 ? horasDiaria : 0;
        ToleranciaMinutos = ValorPrimeiraHora > 0 ? toleranciaMinutos : 0;
        Observacoes = string.IsNullOrWhiteSpace(observacoes) ? null : observacoes.Trim();
        AtualizadoEm = DateTime.UtcNow;
    }

}
