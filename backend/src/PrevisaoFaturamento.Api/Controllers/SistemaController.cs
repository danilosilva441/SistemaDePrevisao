using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PrevisaoFaturamento.Api.Infra;

namespace PrevisaoFaturamento.Api.Controllers;

[ApiController]
[Route("api/sistema")]
[Authorize]
public class SistemaController : ControllerBase
{
    private readonly BackupService _backupService;

    public SistemaController(BackupService backupService)
    {
        _backupService = backupService;
    }

    [HttpGet("backup")]
    public IActionResult BaixarBackup()
    {
        var bytes = _backupService.GerarBackupEmBytes();
        var nomeArquivo = $"backup-previsao-{DateTime.Now:yyyy-MM-dd-HHmm}.db";

        return File(bytes, "application/octet-stream", nomeArquivo);
    }
}
