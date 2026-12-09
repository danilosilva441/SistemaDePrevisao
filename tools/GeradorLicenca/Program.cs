using System.Security.Cryptography;
using System.Text;

// Mesma chave secreta configurada no LicencaService.cs
const string ChaveSecretaMestra = "DSSysTech#PrevisaoFaturamento#2026!ChavePrivada";

Console.Write("Informe o Código da Máquina (ex: A1B2-C3D4-E5F6): ");
var codigo = Console.ReadLine()?.Trim().ToUpperInvariant();

if (string.IsNullOrWhiteSpace(codigo))
{
    Console.WriteLine("Código inválido.");
    return;
}

using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(ChaveSecretaMestra));
var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(codigo));
var hex = Convert.ToHexString(hash)[..16];
var chave = $"{hex[..4]}-{hex[4..8]}-{hex[8..12]}-{hex[12..16]}";

Console.WriteLine();
Console.WriteLine($"Chave de Ativação: {chave}");