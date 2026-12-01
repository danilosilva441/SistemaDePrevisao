using PrevisaoFaturamento.Domain.Shared;

namespace PrevisaoFaturamento.Domain.Escalas;

public enum TipoEscala
{
    CincoPorDois = 1,       // 5x2
    DozePorTrintaESeis = 2, // 12x36
    SeisPorUm = 3           // 6x1
}

public enum TipoAusencia
{
    Ferias = 1,
    FolgaExtra = 2,
    Atestado = 3,
    Falta = 4
}

public class Funcionario : Entity
{
    private readonly List<Ausencia> _ausencias = new();

    public Guid UnidadeId { get; private set; }
    public string Nome { get; private set; } = string.Empty;
    public string Cargo { get; private set; } = string.Empty;
    public TipoEscala TipoEscala { get; private set; }
    public TimeOnly HorarioEntrada { get; private set; }
    public TimeOnly HorarioSaida { get; private set; }
    public DateOnly DataInicioCiclo { get; private set; }
    public string DiasFolgaSemana { get; private set; } = string.Empty; // Ex: "0,6" (Dom, Sab)
    public bool IsAtivo { get; private set; }

    public IReadOnlyCollection<Ausencia> Ausencias => _ausencias.AsReadOnly();

    private Funcionario() { }

    public static Result<Funcionario> Criar(
        Guid unidadeId,
        string nome,
        string cargo,
        TipoEscala tipoEscala,
        TimeOnly horarioEntrada,
        TimeOnly horarioSaida,
        DateOnly dataInicioCiclo,
        string? diasFolgaSemana = null)
    {
        if (string.IsNullOrWhiteSpace(nome))
            return Result<Funcionario>.Failure("O nome do funcionário é obrigatório.");

        var funcionario = new Funcionario
        {
            UnidadeId = unidadeId,
            Nome = nome.Trim(),
            Cargo = string.IsNullOrWhiteSpace(cargo) ? "Operador" : cargo.Trim(),
            TipoEscala = tipoEscala,
            HorarioEntrada = horarioEntrada,
            HorarioSaida = horarioSaida,
            DataInicioCiclo = dataInicioCiclo,
            DiasFolgaSemana = diasFolgaSemana?.Trim() ?? string.Empty,
            IsAtivo = true
        };

        return Result<Funcionario>.Success(funcionario);
    }

    public Result<Ausencia> RegistrarAusencia(TipoAusencia tipo, DateOnly dataInicio, DateOnly dataFim, string? observacao = null)
    {
        if (dataFim < dataInicio)
            return Result<Ausencia>.Failure("A data final não pode ser menor que a data inicial.");

        LimparAusenciasNoPeriodo(dataInicio, dataFim);

        var ausencia = new Ausencia(Id, tipo, dataInicio, dataFim, observacao);
        _ausencias.Add(ausencia);
        return Result<Ausencia>.Success(ausencia);
    }

    public void LimparAusenciasNoPeriodo(DateOnly dataInicio, DateOnly dataFim)
    {
        var existentes = _ausencias
            .Where(a => a.DataInicio <= dataFim && a.DataFim >= dataInicio)
            .ToList();

        foreach (var a in existentes)
        {
            _ausencias.Remove(a);

            // Mantém a parte anterior ao corte, se houver
            if (a.DataInicio < dataInicio)
                _ausencias.Add(new Ausencia(Id, a.Tipo, a.DataInicio, dataInicio.AddDays(-1), a.Observacao));

            // Mantém a parte posterior ao corte, se houver
            if (a.DataFim > dataFim)
                _ausencias.Add(new Ausencia(Id, a.Tipo, dataFim.AddDays(1), a.DataFim, a.Observacao));
        }
    }

    public void Desativar() => IsAtivo = false;
}

public class Ausencia : Entity
{
    public Guid FuncionarioId { get; private set; }
    public TipoAusencia Tipo { get; private set; }
    public DateOnly DataInicio { get; private set; }
    public DateOnly DataFim { get; private set; }
    public string? Observacao { get; private set; }

    private Ausencia() { }

    public Ausencia(Guid funcionarioId, TipoAusencia tipo, DateOnly dataInicio, DateOnly dataFim, string? observacao)
    {
        FuncionarioId = funcionarioId;
        Tipo = tipo;
        DataInicio = dataInicio;
        DataFim = dataFim;
        Observacao = observacao?.Trim();
    }
}