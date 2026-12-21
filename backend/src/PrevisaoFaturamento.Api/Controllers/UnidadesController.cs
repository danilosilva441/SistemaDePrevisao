using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PrevisaoFaturamento.Application.Unidades;
using PrevisaoFaturamento.Domain.Shared;
using PrevisaoFaturamento.Api.Infra;
using PrevisaoFaturamento.Application.Identidade;

namespace PrevisaoFaturamento.Api.Controllers;

[ApiController]
[Route("api/unidades")]
[Authorize] // Exige o JWT do Gestor
public class UnidadesController : ControllerBase
{
    private readonly CriarUnidadeUseCase _criarUnidade;
    private readonly ListarUnidadesUseCase _listarUnidades;
    private readonly DesativarUnidadeUseCase _desativarUnidade;
    private readonly ObterDetalhesUnidadeUseCase _obterDetalhesUnidade;
    private readonly GerenciarTarifarioUseCase _gerenciarTarifario;

    public UnidadesController(
        CriarUnidadeUseCase criarUnidade,
        ListarUnidadesUseCase listarUnidades,
        DesativarUnidadeUseCase desativarUnidade,
        ObterDetalhesUnidadeUseCase obterDetalhesUnidade,
        GerenciarTarifarioUseCase gerenciarTarifario
    )
    {
        _criarUnidade = criarUnidade;
        _listarUnidades = listarUnidades;
        _desativarUnidade = desativarUnidade;
        _obterDetalhesUnidade = obterDetalhesUnidade;
        _gerenciarTarifario = gerenciarTarifario;
    }

    private Guid ObterGestorId()
    {
        var claimId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.Parse(claimId!);
    }

    [HttpPost]
    [ProducesResponseType(typeof(UnidadeResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Criar(
        [FromBody] CriarUnidadeRequest request,
        CancellationToken cancellationToken
    )
    {
        var result = await _criarUnidade.ExecutarAsync(ObterGestorId(), request, cancellationToken);

        if (result.IsFailure)
            return ToProblemResult(result);

        return CreatedAtAction(nameof(Listar), new { id = result.Data!.Id }, result.Data);
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<UnidadeResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Listar(
        [FromQuery] int? ano,
        [FromQuery] int? mes,
        CancellationToken cancellationToken
    )
    {
        var result = await _listarUnidades.ExecutarAsync(
            ObterGestorId(),
            ano,
            mes,
            cancellationToken
        );
        return result.IsSuccess ? Ok(result.Data) : ToProblemResult(result);
    }


    [HttpGet("{id:guid}/detalhes")]
    [ProducesResponseType(typeof(UnidadeDetalhesResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObterDetalhes(
        Guid id,
        [FromQuery] int? ano,
        [FromQuery] int? mes,
        CancellationToken ct
    )
    {
        var result = await _obterDetalhesUnidade.ExecutarAsync(id, ObterGestorId(), ano, mes, ct);
        return result.IsSuccess ? Ok(result.Data) : ToProblemResult(result);
    }

    [HttpPatch("{id:guid}/desativar")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Desativar(Guid id, CancellationToken cancellationToken)
    {
        var result = await _desativarUnidade.ExecutarAsync(id, ObterGestorId(), cancellationToken);

        if (result.IsFailure)
            return ToProblemResult(result);

        return NoContent();
    }

    private IActionResult ToProblemResult(Result result)
    {
        var statusCode = result.TipoErro switch
        {
            TipoErro.NaoEncontrado => StatusCodes.Status404NotFound,
            TipoErro.Conflito => StatusCodes.Status409Conflict,
            TipoErro.Validacao => StatusCodes.Status400BadRequest,
            _ => StatusCodes.Status400BadRequest,
        };

        return Problem(
            title: "Falha na requisição",
            detail: result.ErrorMessage,
            statusCode: statusCode
        );
    }

    [HttpPut("{id:guid}/meta-mensal")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DefinirMetaMensal(
        Guid id,
        [FromBody] DefinirMetaMensalRequest request,
        CancellationToken ct
    )
    {
        var result = await _obterDetalhesUnidade.DefinirMetaDoMesAsync(
            id,
            ObterGestorId(),
            request,
            ct
        );
        return result.IsSuccess ? NoContent() : ToProblemResult(result);
    }

    [HttpPatch("{id:guid}/reativar")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Reativar(Guid id, CancellationToken cancellationToken)
    {
        var result = await _desativarUnidade.ReativarAsync(id, ObterGestorId(), cancellationToken);
        return result.IsSuccess ? NoContent() : ToProblemResult(result);
    }

    [HttpGet("resumo-geral")]
    [ProducesResponseType(typeof(ResumoGeralResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ObterResumoGeral(
        [FromQuery] int? ano,
        [FromQuery] int? mes,
        CancellationToken cancellationToken
    )
    {
        var result = await _listarUnidades.ObterResumoGeralAsync(
            ObterGestorId(),
            ano,
            mes,
            cancellationToken
        );
        return result.IsSuccess ? Ok(result.Data) : ToProblemResult(result);
    }


    [HttpPut("{id:guid}/funcionamento")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AtualizarFuncionamento(
        Guid id,
        [FromBody] AtualizarFuncionamentoRequest request,
        CancellationToken cancellationToken
    )
    {
        var result = await _obterDetalhesUnidade.AtualizarFuncionamentoAsync(
            id,
            ObterGestorId(),
            request,
            cancellationToken
        );
        return result.IsSuccess ? NoContent() : ToProblemResult(result);
    }

        [HttpGet("{id:guid}/exportar")]
    public async Task<IActionResult> ExportarCsv(
        Guid id,
        [FromQuery] int? ano,
        [FromQuery] int? mes,
        CancellationToken ct
    )
    {
        var hoje = DateTime.Now;
        var anoAlvo = ano ?? hoje.Year;
        var mesAlvo = mes ?? hoje.Month;

        // Use exatamente a mesma chamada do seu endpoint ObterDetalhes
        var result = await _obterDetalhesUnidade.ExecutarAsync(
            id,
            ObterGestorId(),
            anoAlvo,
            mesAlvo,
            ct
        );

        if (result.IsFailure)
            return ToProblemResult(result);

        var bytes = RelatorioCsvService.GerarCsvMensal(result.Data!, anoAlvo, mesAlvo);
        var nomeSeguro = string.Concat(
                result.Data!.Nome.Select(c => char.IsLetterOrDigit(c) ? c : '-')
            )
            .Trim('-')
            .ToLowerInvariant();

        var nomeArquivo = $"relatorio-{nomeSeguro}-{anoAlvo}-{mesAlvo:00}.csv";
        return File(bytes, "text/csv; charset=utf-8", nomeArquivo);
    }

        [HttpPatch("{id:guid}/controle-vagas")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AtualizarControleVagas(
        Guid id,
        [FromBody] AtualizarControleVagasRequest request,
        CancellationToken ct)
    {
        var result = await _gerenciarTarifario.AtualizarControleVagasAsync(
            id, ObterGestorId(), request.PossuiControleVagas, ct);
        return result.IsSuccess ? NoContent() : ToProblemResult(result);
    }

    [HttpGet("{id:guid}/tarifario")]
    [ProducesResponseType(typeof(TarifarioUnidadeResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObterTarifario(Guid id, CancellationToken ct)
    {
        var result = await _gerenciarTarifario.ObterAsync(id, ObterGestorId(), ct);
        return result.IsSuccess ? Ok(result.Data) : ToProblemResult(result);
    }

    [HttpPut("{id:guid}/tarifario")]
    [ProducesResponseType(typeof(TarifarioUnidadeResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SalvarTarifario(
        Guid id,
        [FromBody] SalvarTarifarioRequest request,
        CancellationToken ct)
    {
        var result = await _gerenciarTarifario.SalvarAsync(id, ObterGestorId(), request, ct);
        return result.IsSuccess ? Ok(result.Data) : ToProblemResult(result);
    }


}
