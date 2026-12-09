using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PrevisaoFaturamento.Api.Licenciamento;

namespace PrevisaoFaturamento.Api.Controllers;

public record StatusLicencaResponse(bool Licenciada, string CodigoMaquina);
public record AtivarLicencaRequest(string Chave);

[ApiController]
[Route("api/licenca")]
[AllowAnonymous]
public class LicencaController : ControllerBase
{
    private readonly LicencaService _licencaService;

    public LicencaController(LicencaService licencaService)
    {
        _licencaService = licencaService;
    }

    [HttpGet("status")]
    public ActionResult<StatusLicencaResponse> ObterStatus()
    {
        return Ok(new StatusLicencaResponse(
            _licencaService.EstaLicenciada(),
            _licencaService.ObterCodigoMaquina()));
    }

    [HttpPost("ativar")]
    public IActionResult Ativar([FromBody] AtivarLicencaRequest request)
    {
        if (!_licencaService.Ativar(request.Chave))
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Chave inválida",
                Detail = "A chave informada não corresponde a este computador."
            });
        }

        return Ok(new StatusLicencaResponse(true, _licencaService.ObterCodigoMaquina()));
    }
}