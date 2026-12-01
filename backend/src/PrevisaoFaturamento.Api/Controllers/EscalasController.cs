using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PrevisaoFaturamento.Application.Escalas;

namespace PrevisaoFaturamento.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/unidades/{unidadeId:guid}/escalas")]
public class EscalasController : ControllerBase
{
    private readonly EscalaUseCases _useCases;

    public EscalasController(EscalaUseCases useCases) => _useCases = useCases;

    private Guid ObterGestorId() => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet]
    public async Task<IActionResult> Listar(Guid unidadeId, CancellationToken ct)
    {
        var res = await _useCases.ListarAsync(unidadeId, ObterGestorId(), ct);
        return res.IsSuccess ? Ok(res.Data) : NotFound(new { detail = res.ErrorMessage });
    }

    [HttpPost("funcionarios")]
    public async Task<IActionResult> CriarFuncionario(Guid unidadeId, [FromBody] CriarFuncionarioRequest req, CancellationToken ct)
    {
        var res = await _useCases.CriarFuncionarioAsync(unidadeId, ObterGestorId(), req, ct);
        return res.IsSuccess ? Ok(res.Data) : BadRequest(new { detail = res.ErrorMessage });
    }

    [HttpPost("funcionarios/{funcionarioId:guid}/ausencias")]
    public async Task<IActionResult> RegistrarAusencia(Guid unidadeId, Guid funcionarioId, [FromBody] RegistrarAusenciaRequest req, CancellationToken ct)
    {
        var res = await _useCases.RegistrarAusenciaAsync(unidadeId, funcionarioId, ObterGestorId(), req, ct);
        return res.IsSuccess ? Ok(res.Data) : BadRequest(new { detail = res.ErrorMessage });
    }

    [HttpDelete("funcionarios/{funcionarioId:guid}")]
    public async Task<IActionResult> Desativar(Guid unidadeId, Guid funcionarioId, CancellationToken ct)
    {
        var res = await _useCases.DesativarFuncionarioAsync(unidadeId, funcionarioId, ObterGestorId(), ct);
        return res.IsSuccess ? NoContent() : NotFound(new { detail = res.ErrorMessage });
    }

    [HttpDelete("funcionarios/{funcionarioId:guid}/ausencias")]
    public async Task<IActionResult> LimparAusencias(
        Guid unidadeId,
        Guid funcionarioId,
        [FromQuery] DateOnly dataInicio,
        [FromQuery] DateOnly dataFim,
        CancellationToken ct)
    {
        var res = await _useCases.LimparAusenciasAsync(unidadeId, funcionarioId, ObterGestorId(), dataInicio, dataFim, ct);
        return res.IsSuccess ? Ok(res.Data) : BadRequest(new { detail = res.ErrorMessage });
    }
}