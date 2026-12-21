using PrevisaoFaturamento.Domain.Unidades;

namespace PrevisaoFaturamento.Domain.Vagas;

public class VagaEstacionamento
{
    public Guid Id { get; private set; }
    public Guid UnidadeId { get; private set; }
    public int Numero { get; private set; }
    public string Localizacao { get; private set; } = string.Empty;
    public string Sala { get; private set; } = string.Empty;
    public string Empresa { get; private set; } = string.Empty;
    public TipoVaga Tipo { get; private set; }
    public DateTime AtualizadoEm { get; private set; }

    public Unidade? Unidade { get; private set; }

    private VagaEstacionamento() { }

    public VagaEstacionamento(
        Guid unidadeId,
        int numero,
        string localizacao,
        string sala,
        string empresa,
        TipoVaga tipo = TipoVaga.Comum)
    {
        Id = Guid.NewGuid();
        UnidadeId = unidadeId;
        Atualizar(numero, localizacao, sala, empresa, tipo);
    }

    public void Atualizar(
        int numero,
        string localizacao,
        string sala,
        string empresa,
        TipoVaga tipo)
    {
        if (numero <= 0)
            throw new ArgumentException("O número da vaga deve ser maior que zero.", nameof(numero));

        if (string.IsNullOrWhiteSpace(localizacao))
            throw new ArgumentException("A localização é obrigatória.", nameof(localizacao));

        if (string.IsNullOrWhiteSpace(sala))
            throw new ArgumentException("A sala é obrigatória.", nameof(sala));

        if (string.IsNullOrWhiteSpace(empresa))
            throw new ArgumentException("A empresa é obrigatória.", nameof(empresa));

        Numero = numero;
        Localizacao = localizacao.Trim();
        Sala = sala.Trim();
        Empresa = empresa.Trim();
        Tipo = tipo;
        AtualizadoEm = DateTime.UtcNow;
    }

    public void AlterarEmpresa(string novaEmpresa, TipoVaga? novoTipo = null)
    {
        if (string.IsNullOrWhiteSpace(novaEmpresa))
            throw new ArgumentException("O nome da empresa é obrigatório.", nameof(novaEmpresa));

        Empresa = novaEmpresa.Trim();
        if (novoTipo.HasValue)
            Tipo = novoTipo.Value;

        AtualizadoEm = DateTime.UtcNow;
    }
}
