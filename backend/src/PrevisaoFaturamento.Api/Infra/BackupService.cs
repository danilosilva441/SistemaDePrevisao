using Microsoft.Data.Sqlite;

namespace PrevisaoFaturamento.Api.Infra;

public class BackupService
{
    private readonly ILogger<BackupService> _logger;

    public BackupService(ILogger<BackupService> logger)
    {
        _logger = logger;
    }

    public void ExecutarBackupDiarioSeNecessario()
    {
        if (!File.Exists(AppPaths.DatabaseFile)) return;

        var destinoHoje = Path.Combine(AppPaths.BackupsDir, $"previsao-{DateTime.Now:yyyy-MM-dd}.db");
        if (File.Exists(destinoHoje)) return;

        try
        {
            CriarCopiaSegura(destinoHoje);
            LimparBackupsAntigos();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Falha ao executar backup automático do banco SQLite.");
        }
    }

    public byte[] GerarBackupEmBytes()
    {
        var tempFile = Path.Combine(AppPaths.BackupsDir, $"download-temp-{Guid.NewGuid():N}.db");
        try
        {
            CriarCopiaSegura(tempFile);
            return File.ReadAllBytes(tempFile);
        }
        finally
        {
            if (File.Exists(tempFile)) File.Delete(tempFile);
        }
    }

    private static void CriarCopiaSegura(string destino)
    {
        using var origem = new SqliteConnection($"Data Source={AppPaths.DatabaseFile}");
        using var copia = new SqliteConnection($"Data Source={destino}");
        origem.Open();
        copia.Open();
        origem.BackupDatabase(copia);
    }

    private static void LimparBackupsAntigos()
    {
        var antigos = Directory.GetFiles(AppPaths.BackupsDir, "previsao-*.db")
            .OrderByDescending(f => f)
            .Skip(15);

        foreach (var arq in antigos) File.Delete(arq);
    }
}
