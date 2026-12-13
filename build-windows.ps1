$ErrorActionPreference = "Stop"

$root = $PSScriptRoot
$frontendDir = Join-Path $root "frontend"
$apiProject = Join-Path $root "backend\src\PrevisaoFaturamento.Api\PrevisaoFaturamento.Api.csproj"
$wwwrootDir = Join-Path $root "backend\src\PrevisaoFaturamento.Api\wwwroot"
$outputDir = Join-Path $root "dist-windows"
$issScript = Join-Path $root "installer.iss"

Write-Host "`n[1/5] Compilando Angular (Producao)..." -ForegroundColor Cyan
Push-Location $frontendDir
npm run build
if ($LASTEXITCODE -ne 0) { Pop-Location; throw "Falha no build do Angular." }
Pop-Location

Write-Host "`n[2/5] Copiando frontend para wwwroot..." -ForegroundColor Cyan
$indexFile = Get-ChildItem -Path (Join-Path $frontendDir "dist") -Filter "index.html" -Recurse | Select-Object -First 1
if (-not $indexFile) {
    throw "index.html nao encontrado em frontend\dist."
}

if (Test-Path $wwwrootDir) { Remove-Item $wwwrootDir -Recurse -Force }
New-Item -ItemType Directory -Path $wwwrootDir -Force | Out-Null
Copy-Item -Path "$($indexFile.DirectoryName)\*" -Destination $wwwrootDir -Recurse -Force

Write-Host "`n[3/5] Publicando executavel .NET 8 sem console (win-x64)..." -ForegroundColor Cyan
if (Test-Path $outputDir) { Remove-Item $outputDir -Recurse -Force }

dotnet publish $apiProject `
    -c Release `
    -r win-x64 `
    --self-contained true `
    -o $outputDir `
    -p:SemConsole=true `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:EnableCompressionInSingleFile=true `
    -p:DebugType=None `
    -p:DebugSymbols=false

if ($LASTEXITCODE -ne 0) { throw "Falha no dotnet publish." }

Write-Host "`n[4/5] Limpando arquivos de desenvolvimento..." -ForegroundColor Cyan
$devConfig = Join-Path $outputDir "appsettings.Development.json"
if (Test-Path $devConfig) { Remove-Item $devConfig -Force }

Write-Host "`n[5/5] Gerando instalador Windows (Inno Setup)..." -ForegroundColor Cyan
$isccPaths = @(
    "${env:ProgramFiles}\Inno Setup 7\ISCC.exe",
    "${env:ProgramFiles(x86)}\Inno Setup 7\ISCC.exe",
    "${env:LOCALAPPDATA}\Programs\Inno Setup 7\ISCC.exe",
    "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe",
    "${env:ProgramFiles}\Inno Setup 6\ISCC.exe",
    "${env:LOCALAPPDATA}\Programs\Inno Setup 6\ISCC.exe"
)
$iscc = $isccPaths | Where-Object { Test-Path $_ } | Select-Object -First 1

if (-not $iscc) {
    Write-Warning "Inno Setup 6 (ISCC.exe) nao encontrado. Instale com: winget install JRSoftware.InnoSetup"
    exit 0
}

& $iscc $issScript
if ($LASTEXITCODE -ne 0) { throw "Falha ao gerar o instalador no Inno Setup." }

Write-Host "`nInstalador gerado com sucesso em: $root\dist-installer" -ForegroundColor Green