; Inno Setup script for ComfyUiWorkflowTenkenLedger
#define MyAppName "ComfyUIワークフロー点検台帳(無料版)"
#define MyAppVersion "1.0.0"
#define MyAppExeName "ComfyUiWorkflowTenkenLedger.exe"

[Setup]
AppId={{2B1EAA0A-436D-588F-8147-66BA897D8995}}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
DefaultDirName={autopf}\ComfyUiWorkflowTenkenLedger
DefaultGroupName={#MyAppName}
OutputDir=..\publish\installer
OutputBaseFilename=ComfyUiWorkflowTenkenLedger-Setup
Compression=lzma
SolidCompression=yes
WizardStyle=modern
PrivilegesRequired=lowest
ArchitecturesInstallIn64BitMode=x64compatible

[Languages]
Name: "japanese"; MessagesFile: "compiler:Languages\Japanese.isl"

[Tasks]
Name: "desktopicon"; Description: "デスクトップにアイコンを作成"; GroupDescription: "追加タスク:"; Flags: unchecked

[Files]
Source: "..\publish\app\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "起動する"; Flags: nowait postinstall skipifsilent
