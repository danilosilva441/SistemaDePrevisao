using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PrevisaoFaturamento.Application.Unidades;
using PrevisaoFaturamento.Domain.Shared;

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

    public UnidadesController(
        CriarUnidadeUseCase criarUnidade,
        ListarUnidadesUseCase listarUnidades,
        DesativarUnidadeUseCase desativarUnidade,
        ObterDetalhesUnidadeUseCase obterDetalhesUnidade
    )
    {
        _criarUnidade = criarUnidade;
        _listarUnidades = listarUnidades;
        _desativarUnidade = desativarUnidade;
        _obterDetalhesUnidade = obterDetalhesUnidade;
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
    public async Task<IActionResult> Listar(CancellationToken cancellationToken)
    {
        var result = await _listarUnidades.ExecutarAsync(ObterGestorId(), cancellationToken);
        return Ok(result.Data);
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
    public async Task<IActionResult> ObterResumoGeral(CancellationToken cancellationToken)
    {
        var result = await _listarUnidades.ObterResumoGeralAsync(
            ObterGestorId(),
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
}
