#define AppName "Previsão de Faturamento"
#define AppVersion "1.1.0"
#define AppPublisher "DS SysTech"
#define AppURL "https://www.dssystech.com"
#define AppExeName "PrevisaoFaturamento.Api.exe"

[Setup]
AppId={{8F4E2A91-6C3D-4B7E-9A15-2D8E4F1C7B03}
AppName={#AppName}
AppVersion={#AppVersion}
VersionInfoVersion={#AppVersion}.0
AppPublisher={#AppPublisher}
AppPublisherURL={#AppURL}
AppSupportURL={#AppURL}

; Instala em %LocalAppData%\Programs\DSSysTech\PrevisaoFaturamento sem exigir senha de administrador
PrivilegesRequired=lowest
DefaultDirName={autopf}\DSSysTech\PrevisaoFaturamento
DisableDirPage=yes
DefaultGroupName={#AppName}
DisableProgramGroupPage=yes

OutputDir=dist-installer
OutputBaseFilename=Instalador-PrevisaoFaturamento-v{#AppVersion}
SetupIconFile=assets\app.ico
UninstallDisplayIcon={app}\{#AppExeName}

Compression=lzma2/ultra64
SolidCompression=yes
WizardStyle=modern
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible

[Languages]
Name: "brazilianportuguese"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"

[Tasks]
Name: "desktopicon"; Description: "Criar atalho na Área de Trabalho"; GroupDescription: "Atalhos adicionais:"

[InstallDelete]
; Remove apenas os arquivos estáticos antigos do Angular, preservando banco e licença
Type: filesandordirs; Name: "{app}\wwwroot"

[Files]
Source: "backend\publish\*"; DestDir: "{app}"; Excludes: "*.db,*.db-wal,*.db-shm,*.lic,appsettings.Development.json"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppExeName}"; WorkingDir: "{app}"; IconFilename: "{app}\{#AppExeName}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExeName}"; WorkingDir: "{app}"; IconFilename: "{app}\{#AppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#AppExeName}"; Description: "Abrir o {#AppName} agora"; Flags: nowait postinstall skipifsilent

[Code]
procedure EncerrarAplicacaoEmExecucao();
var
  ResultCode: Integer;
begin
  Exec('taskkill.exe', '/F /IM {#AppExeName}', '', SW_HIDE, ewWaitUntilTerminated, ResultCode);
  Sleep(800);
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  EncerrarAplicacaoEmExecucao();
  Result := '';
end;

function InitializeUninstall(): Boolean;
begin
  EncerrarAplicacaoEmExecucao();
  Result := True;
end;