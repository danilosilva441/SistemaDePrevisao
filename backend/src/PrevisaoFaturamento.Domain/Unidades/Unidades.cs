using PrevisaoFaturamento.Domain.Shared;

namespace PrevisaoFaturamento.Domain.Unidades;

public class Unidade : Entity
{
    private readonly List<MetaMensalUnidade> _metasMensais = new();

    public Guid UsuarioId { get; private set; }
    public string Nome { get; private set; } = null!;
    public string? Descricao { get; private set; }
    public string? Endereco { get; private set; }
    public Dinheiro MetaMensal { get; private set; }
    public Dinheiro ProjecaoFaturamento { get; private set; }
    public DateOnly DataInicio { get; private set; }
    public DateOnly? DataFim { get; private set; }
    public DateTime? AtualizadoEm { get; private set; }

    public IReadOnlyCollection<MetaMensalUnidade> MetasMensais => _metasMensais.AsReadOnly();

    public bool IsAtivo => DataFim is null || DataFim.Value > DateOnly.FromDateTime(DateTime.UtcNow);

    // Construtor vazio para o EF Core
    private Unidade() { }

    private Unidade(
        Guid usuarioId,
        string nome,
        string? descricao,
        string? endereco,
        Dinheiro metaMensal,
        DateOnly dataInicio,
        DateOnly? dataFim)
    {
        UsuarioId = usuarioId;
        Nome = nome.Trim();
        Descricao = string.IsNullOrWhiteSpace(descricao) ? null : descricao.Trim();
        Endereco = string.IsNullOrWhiteSpace(endereco) ? null : endereco.Trim();
        MetaMensal = metaMensal;
        ProjecaoFaturamento = Dinheiro.Zero;
        DataInicio = dataInicio;
        DataFim = dataFim;
    }

    public static Result<Unidade> Criar(
        Guid usuarioId,
        string nome,
        string? descricao,
        string? endereco,
        decimal metaMensalReais,
        DateOnly? dataInicio = null,
        DateOnly? dataFim = null)
    {
        if (usuarioId == Guid.Empty)
            return Result<Unidade>.Failure("O Gestor responsável pela unidade é obrigatório.");

        if (string.IsNullOrWhiteSpace(nome) || nome.Trim().Length < 2)
            return Result<Unidade>.Failure("O nome da unidade deve ter no mínimo 2 caracteres.");

        var metaResult = Dinheiro.DeReais(metaMensalReais);
        if (metaResult.IsFailure)
            return Result<Unidade>.Failure("A meta mensal não pode ser negativa.");

        var inicio = dataInicio ?? DateOnly.FromDateTime(DateTime.UtcNow);
        if (dataFim.HasValue && dataFim.Value < inicio)
            return Result<Unidade>.Failure("A data de encerramento não pode ser anterior à data de início.");

        return Result<Unidade>.Success(new Unidade(
            usuarioId,
            nome,
            descricao,
            endereco,
            metaResult.Data,
            inicio,
            dataFim));
    }

    public Result Atualizar(
        string nome,
        string? descricao,
        string? endereco,
        decimal metaMensalReais,
        DateOnly dataInicio,
        DateOnly? dataFim)
    {
        if (string.IsNullOrWhiteSpace(nome) || nome.Trim().Length < 2)
            return Result.Failure("O nome da unidade deve ter no mínimo 2 caracteres.");

        var metaResult = Dinheiro.DeReais(metaMensalReais);
        if (metaResult.IsFailure)
            return Result.Failure("A meta mensal não pode ser negativa.");

        if (dataFim.HasValue && dataFim.Value < dataInicio)
            return Result.Failure("A data de encerramento não pode ser anterior à data de início.");

        Nome = nome.Trim();
        Descricao = string.IsNullOrWhiteSpace(descricao) ? null : descricao.Trim();
        Endereco = string.IsNullOrWhiteSpace(endereco) ? null : endereco.Trim();
        MetaMensal = metaResult.Data;
        DataInicio = dataInicio;
        DataFim = dataFim;
        AtualizadoEm = DateTime.UtcNow;

        return Result.Success();
    }

    public Dinheiro ObterMetaDoMes(int ano, int mes)
    {
        var metaEspecifica = _metasMensais.FirstOrDefault(m => m.Ano == ano && m.Mes == mes);
        return metaEspecifica?.Valor ?? MetaMensal;
    }

    public Result DefinirMetaDoMes(int ano, int mes, Dinheiro valor)
    {
        if (mes < 1 || mes > 12)
            return Result.Failure("Mês inválido.");

        if (valor.Centavos <= 0)
            return Result.Failure("A meta deve ser maior que zero.");

        var existente = _metasMensais.FirstOrDefault(m => m.Ano == ano && m.Mes == mes);
        if (existente is not null)
        {
            existente.AtualizarValor(valor);
        }
        else
        {
            _metasMensais.Add(new MetaMensalUnidade(Id, ano, mes, valor));
        }

        AtualizadoEm = DateTime.UtcNow;
        return Result.Success();
    }

    public Result AtualizarProjecao(decimal projecaoReais)
    {
        var projecaoResult = Dinheiro.DeReais(projecaoReais);
        if (projecaoResult.IsFailure)
            return Result.Failure("O valor da projeção não pode ser negativo.");

        ProjecaoFaturamento = projecaoResult.Data;
        AtualizadoEm = DateTime.UtcNow;
        return Result.Success();
    }

    public Result Desativar()
    {
        if (!IsAtivo)
            return Result.Failure("Esta unidade já está desativada.");

        DataFim = DateOnly.FromDateTime(DateTime.UtcNow);
        AtualizadoEm = DateTime.UtcNow;
        return Result.Success();
    }

    public void Reativar()
    {
        DataFim = null;
        AtualizadoEm = DateTime.UtcNow;
    }
}

public class MetaMensalUnidade : Entity
{
    public Guid UnidadeId { get; private set; }
    public int Ano { get; private set; }
    public int Mes { get; private set; }
    public Dinheiro Valor { get; private set; } = Dinheiro.Zero;

    private MetaMensalUnidade() { }

    public MetaMensalUnidade(Guid unidadeId, int ano, int mes, Dinheiro valor)
    {
        UnidadeId = unidadeId;
        Ano = ano;
        Mes = mes;
        Valor = valor;
    }

    public void AtualizarValor(Dinheiro novoValor) => Valor = novoValor;
}