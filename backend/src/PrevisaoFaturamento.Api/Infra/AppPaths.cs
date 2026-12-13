namespace PrevisaoFaturamento.Api.Infra;

public static class AppPaths
{
    public static string BaseDataDir { get; }
    public static string DatabaseFile { get; }
    public static string LicencaFile { get; }
    public static string JwtSecretFile { get; }
    public static string BackupsDir { get; }
    public static string LogsDir { get; }

    static AppPaths()
    {
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        BaseDataDir = Path.Combine(localAppData, "DSSysTech", "PrevisaoFaturamento");
        BackupsDir = Path.Combine(BaseDataDir, "backups");
        LogsDir = Path.Combine(BaseDataDir, "logs");

        Directory.CreateDirectory(BaseDataDir);
        Directory.CreateDirectory(BackupsDir);
        Directory.CreateDirectory(LogsDir);

        DatabaseFile = Path.Combine(BaseDataDir, "previsao.db");
        LicencaFile = Path.Combine(BaseDataDir, "licenca.key");
        JwtSecretFile = Path.Combine(BaseDataDir, "jwt.key");
    }

    public static string ObterOuGerarChaveJwt()
    {
        if (File.Exists(JwtSecretFile))
        {
            var existente = File.ReadAllText(JwtSecretFile).Trim();
            if (existente.Length >= 32) return existente;
        }

        var bytes = System.Security.Cryptography.RandomNumberGenerator.GetBytes(48);
        var novaChave = Convert.ToBase64String(bytes);
        File.WriteAllText(JwtSecretFile, novaChave);
        return novaChave;
    }

    
}
