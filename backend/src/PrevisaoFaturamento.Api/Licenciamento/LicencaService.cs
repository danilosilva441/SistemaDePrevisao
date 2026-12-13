using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Win32;
using PrevisaoFaturamento.Api.Infra;

namespace PrevisaoFaturamento.Api.Licenciamento;

public class LicencaService
{
    // Troque por uma frase secreta sua antes de compilar o .exe final
    private const string ChaveSecretaMestra = "DSSysTech#PrevisaoFaturamento#2026!ChavePrivada";
    private readonly string _caminhoArquivoLicenca;
    private readonly string _codigoMaquina;

    public LicencaService()
    {
        // Salva a licença na mesma pasta do executável (.exe)
        _caminhoArquivoLicenca = AppPaths.LicencaFile;
        _codigoMaquina = GerarCodigoMaquina();
    }

    public string ObterCodigoMaquina() => _codigoMaquina;

    public bool EstaLicenciada()
    {
        if (!File.Exists(_caminhoArquivoLicenca))
            return false;

        try
        {
            var chaveSalva = File.ReadAllText(_caminhoArquivoLicenca).Trim();
            return ValidarChave(chaveSalva);
        }
        catch
        {
            return false;
        }
    }

    public bool ValidarChave(string? chaveInformada)
    {
        if (string.IsNullOrWhiteSpace(chaveInformada))
            return false;

        var esperada = CalcularChaveEsperada(_codigoMaquina);
        var informadaLimpa = chaveInformada.Trim().ToUpperInvariant();

        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(esperada),
            Encoding.UTF8.GetBytes(informadaLimpa));
    }

    public bool Ativar(string chaveInformada)
    {
        if (!ValidarChave(chaveInformada))
            return false;

        File.WriteAllText(_caminhoArquivoLicenca, chaveInformada.Trim().ToUpperInvariant());
        return true;
    }

    public static string CalcularChaveEsperada(string codigoMaquina)
    {
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(ChaveSecretaMestra));
        var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(codigoMaquina.Trim().ToUpperInvariant()));
        var hex = Convert.ToHexString(hash)[..16]; // 16 caracteres -> XXXX-XXXX-XXXX-XXXX

        return $"{hex[..4]}-{hex[4..8]}-{hex[8..12]}-{hex[12..16]}";
    }

    private static string GerarCodigoMaquina()
    {
        var identificadorBruto = ObterIdentificadorHardware();
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes($"PF-HWID::{identificadorBruto}"));
        var hex = Convert.ToHexString(hash)[..12]; // 12 caracteres -> XXXX-XXXX-XXXX

        return $"{hex[..4]}-{hex[4..8]}-{hex[8..12]}";
    }

    private static string ObterIdentificadorHardware()
    {
        if (OperatingSystem.IsWindows())
        {
            var guidWindows = LerMachineGuidWindows();
            if (!string.IsNullOrWhiteSpace(guidWindows))
                return $"{guidWindows}|{Environment.MachineName}";
        }

        if (OperatingSystem.IsLinux() && File.Exists("/etc/machine-id"))
        {
            var machineId = File.ReadAllText("/etc/machine-id").Trim();
            if (!string.IsNullOrWhiteSpace(machineId))
                return $"{machineId}|{Environment.MachineName}";
        }

        return $"{Environment.MachineName}|{Environment.OSVersion}|{Environment.ProcessorCount}";
    }

    [SupportedOSPlatform("windows")]
    private static string? LerMachineGuidWindows()
    {
        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Cryptography");
            return key?.GetValue("MachineGuid")?.ToString();
        }
        catch
        {
            return null;
        }
    }
}