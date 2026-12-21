using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PrevisaoFaturamento.Application.Vagas;

namespace PrevisaoFaturamento.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/unidades/{unidadeId:guid}/vagas")]
public class VagasController : ControllerBase
{
    private const long TamanhoMaximoExcelBytes = 5 * 1024 * 1024; // 5 MB
    private readonly VagaService _service;

    public VagasController(VagaService service)
    {
        _service = service;
    }

    [HttpGet("paletas-prontas")]
    public ActionResult<IReadOnlyList<PaletaPresetResponse>> ListarPaletasProntas() =>
        Ok(_service.ListarPaletasProntas());

    [HttpGet]
    public async Task<ActionResult<PainelVagasResponse>> ObterPainel(
        Guid unidadeId,
        [FromQuery] string? busca,
        CancellationToken ct)
    {
        try
        {
            var painel = await _service.ObterPainelAsync(unidadeId, ObterGestorId(), busca, ct);
            return Ok(painel);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new ProblemDetails { Title = "Operação não encontrada", Detail = ex.Message });
        }
    }

    [HttpPost]
    public async Task<ActionResult<IReadOnlyList<VagaItemResponse>>> CriarVagas(
        Guid unidadeId,
        [FromBody] CriarVagasRequest req,
        CancellationToken ct)
    {
        try
        {
            var criadas = await _service.CriarVagasAsync(unidadeId, ObterGestorId(), req, ct);
            return CreatedAtAction(nameof(ObterPainel), new { unidadeId }, criadas);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new ProblemDetails { Title = "Operação não encontrada", Detail = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new ProblemDetails { Title = "Conflito de numeração", Detail = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new ProblemDetails { Title = "Dados inválidos", Detail = ex.Message });
        }
    }

    [HttpPut("{vagaId:guid}")]
    public async Task<ActionResult<VagaItemResponse>> AtualizarVaga(
        Guid unidadeId,
        Guid vagaId,
        [FromBody] AtualizarVagaRequest req,
        CancellationToken ct)
    {
        try
        {
            var atualizada = await _service.AtualizarVagaAsync(unidadeId, vagaId, ObterGestorId(), req, ct);
            return Ok(atualizada);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new ProblemDetails { Title = "Registro não encontrado", Detail = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new ProblemDetails { Title = "Conflito de numeração", Detail = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new ProblemDetails { Title = "Dados inválidos", Detail = ex.Message });
        }
    }

    [HttpPut("lote-sala")]
    public async Task<ActionResult> AtualizarLoteSala(
        Guid unidadeId,
        [FromBody] AtualizarLoteSalaRequest req,
        CancellationToken ct)
    {
        try
        {
            var afetadas = await _service.AtualizarLoteSalaAsync(unidadeId, ObterGestorId(), req, ct);
            return Ok(new { vagasAtualizadas = afetadas });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new ProblemDetails { Title = "Grupo não encontrado", Detail = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new ProblemDetails { Title = "Dados inválidos", Detail = ex.Message });
        }
    }

    [HttpDelete("{vagaId:guid}")]
    public async Task<IActionResult> RemoverVaga(Guid unidadeId, Guid vagaId, CancellationToken ct)
    {
        try
        {
            await _service.RemoverVagaAsync(unidadeId, vagaId, ObterGestorId(), ct);
            return NoContent();
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new ProblemDetails { Title = "Registro não encontrado", Detail = ex.Message });
        }
    }

    [HttpPut("cores")]
    public async Task<IActionResult> SalvarPaletaCores(
        Guid unidadeId,
        [FromBody] SalvarPaletaCoresRequest req,
        CancellationToken ct)
    {
        try
        {
            await _service.SalvarPaletaCoresAsync(unidadeId, ObterGestorId(), req, ct);
            return NoContent();
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new ProblemDetails { Title = "Operação não encontrada", Detail = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new ProblemDetails { Title = "Paleta inválida", Detail = ex.Message });
        }
    }

    [HttpPost("importar-excel")]
    [RequestSizeLimit(TamanhoMaximoExcelBytes)]
    public async Task<ActionResult<ResultadoImportacaoVagasResponse>> ImportarExcel(
        Guid unidadeId,
        IFormFile? arquivo,
        CancellationToken ct)
    {
        if (arquivo is null || arquivo.Length == 0)
            return BadRequest(new ProblemDetails { Title = "Arquivo obrigatório", Detail = "Envie um arquivo .xlsx válido." });

        if (!Path.GetExtension(arquivo.FileName).Equals(".xlsx", StringComparison.OrdinalIgnoreCase))
            return BadRequest(new ProblemDetails { Title = "Formato inválido", Detail = "Apenas planilhas .xlsx são suportadas." });

        try
        {
            await using var stream = arquivo.OpenReadStream();
            var resultado = await _service.ImportarExcelAsync(unidadeId, ObterGestorId(), stream, ct);
            return Ok(resultado);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new ProblemDetails { Title = "Operação não encontrada", Detail = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new ProblemDetails { Title = "Planilha inválida", Detail = ex.Message });
        }
    }

    [HttpGet("exportar-pdf")]
    public async Task<IActionResult> ExportarPdf(Guid unidadeId, CancellationToken ct)
    {
        try
        {
            var (bytes, nomeArquivo) = await _service.ExportarPdfAsync(unidadeId, ObterGestorId(), ct);
            return File(bytes, "application/pdf", nomeArquivo);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new ProblemDetails { Title = "Operação não encontrada", Detail = ex.Message });
        }
    }

    [HttpGet("exportar-excel")]
    public async Task<IActionResult> ExportarExcel(Guid unidadeId, CancellationToken ct)
    {
        try
        {
            var (bytes, nomeArquivo) = await _service.ExportarExcelAsync(unidadeId, ObterGestorId(), ct);
            return File(
                bytes,
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                nomeArquivo);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new ProblemDetails { Title = "Operação não encontrada", Detail = ex.Message });
        }
    }

    private Guid ObterGestorId()
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(claim, out var id)
            ? id
            : throw new UnauthorizedAccessException("Identificador do gestor ausente no token.");
    }
}
