; Instalador do HeadFocus (Inno Setup 6). Os comandos estão no README.
#define App "..\dist\app\HeadFocus.exe"
#define Version GetStringFileInfo(App, "ProductVersion")

[Setup]
AppId={{6B0E2F0B-6C0E-4C53-9B0D-8E1C5C6F2A71}
AppName=HeadFocus
AppVersion={#Version}
AppPublisher=Marcos Azevedo
AppPublisherURL=https://github.com/m4rcosazevedo
VersionInfoVersion={#Version}
; Instala em Arquivos de Programas porque o Reparar abre este mesmo .exe como administrador:
; em uma pasta comum, qualquer programa do usuário poderia trocá-lo antes.
PrivilegesRequired=admin
; /CURRENTUSER existe só para testar o instalador sem administrador.
PrivilegesRequiredOverridesAllowed=commandline
DefaultDirName={autopf}\HeadFocus
DisableProgramGroupPage=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
AppMutex=Local\HeadFocus
SetupIconFile=..\src\HeadFocus\HeadFocus.ico
UninstallDisplayIcon={app}\HeadFocus.exe
WizardStyle=modern
WizardImageFile=..\assets\installer.png
WizardSmallImageFile=..\assets\icon.png
DisableWelcomePage=no
SolidCompression=yes
OutputDir=..\dist
OutputBaseFilename=HeadFocus-Setup-{#Version}

[Languages]
Name: "ptbr"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; Flags: unchecked

[Files]
Source: "..\dist\app\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs

[Icons]
Name: "{autoprograms}\HeadFocus"; Filename: "{app}\HeadFocus.exe"
Name: "{autodesktop}\HeadFocus"; Filename: "{app}\HeadFocus.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\HeadFocus.exe"; Description: "{cm:LaunchProgram,HeadFocus}"; Flags: postinstall nowait skipifsilent
