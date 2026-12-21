using PrevisaoFaturamento.Domain.Shared;
using PrevisaoFaturamento.Domain.Vagas;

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

    // Propriedades na classe Unidade:
    public string DiasFuncionamento { get; private set; } = "1,2,3,4,5,6"; // 0=Dom..6=Sáb
    public TimeOnly HorarioAbertura { get; private set; } = new(8, 0);
    public TimeOnly HorarioFechamento { get; private set; } = new(18, 0);

    public IReadOnlyCollection<MetaMensalUnidade> MetasMensais => _metasMensais.AsReadOnly();

    public bool IsAtivo =>
        DataFim is null || DataFim.Value > DateOnly.FromDateTime(DateTime.UtcNow);

    // Construtor vazio para o EF Core
    private Unidade() { }


public bool PossuiControleVagas { get; private set; }

public TarifaOperacao? Tarifa { get; private set; }
public ICollection<PlanoMensalista> PlanosMensalistas { get; private set; } = new List<PlanoMensalista>();
public ICollection<VagaEstacionamento> Vagas { get; private set; } = new List<VagaEstacionamento>();
public ICollection<CorLocalizacaoVaga> CoresLocalizacoes { get; private set; } = new List<CorLocalizacaoVaga>();

public void ConfigurarControleVagas(bool ativo)
{
    PossuiControleVagas = ativo;
}



    private Unidade(
        Guid usuarioId,
        string nome,
        string? descricao,
        string? endereco,
        Dinheiro metaMensal,
        DateOnly dataInicio,
        DateOnly? dataFim
    )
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
        DateOnly? dataFim = null
    )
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
            return Result<Unidade>.Failure(
                "A data de encerramento não pode ser anterior à data de início."
            );

        return Result<Unidade>.Success(
            new Unidade(usuarioId, nome, descricao, endereco, metaResult.Data, inicio, dataFim)
        );
    }

    public Result Atualizar(
        string nome,
        string? descricao,
        string? endereco,
        decimal metaMensalReais,
        DateOnly dataInicio,
        DateOnly? dataFim
    )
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

    public object ObterMetaDoMes(object year, object month)
    {
        throw new NotImplementedException();
    }

    // Métodos na classe Unidade:
    public Result AtualizarFuncionamento(
        string diasFuncionamento,
        TimeOnly abertura,
        TimeOnly fechamento
    )
    {
        if (string.IsNullOrWhiteSpace(diasFuncionamento))
            return Result.Failure("Informe ao menos um dia de funcionamento.");

        if (fechamento <= abertura)
            return Result.Failure("O horário de fechamento deve ser maior que o de abertura.");

        DiasFuncionamento = diasFuncionamento.Trim();
        HorarioAbertura = abertura;
        HorarioFechamento = fechamento;
        AtualizadoEm = DateTime.UtcNow;
        return Result.Success();
    }

    public HashSet<int> ObterConjuntoDiasFuncionamento()
    {
        var dias = DiasFuncionamento
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(d => int.TryParse(d, out var n) ? n : -1)
            .Where(n => n is >= 0 and <= 6)
            .ToHashSet();

        return dias.Count > 0 ? dias : new HashSet<int> { 0, 1, 2, 3, 4, 5, 6 };
    }

    public int ContarDiasOperacionais(int ano, int mes, int diaInicio = 1, int? diaFim = null)
    {
        var ultimoDia = diaFim ?? DateTime.DaysInMonth(ano, mes);
        if (diaInicio > ultimoDia)
            return 0;

        var diasAtivos = ObterConjuntoDiasFuncionamento();
        var total = 0;

        for (var dia = diaInicio; dia <= ultimoDia; dia++)
        {
            var diaSemana = (int)new DateOnly(ano, mes, dia).DayOfWeek;
            if (diasAtivos.Contains(diaSemana))
                total++;
        }

        return total;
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
