; ============================================================
; SYSVITALS SUITE
; Instalador para Windows x64
; ============================================================

#define MyAppName "SysVitals Suite"
#define MyAppVersion "1.0.0"
#define MyAppExeName "SysVitalsSuite.exe"

[Setup]
; Firma digital de desarrollo.
SignTool=SysVitalsSign

; Firmar también el desinstalador.
SignedUninstaller=yes

; Identificador estable para futuras actualizaciones.
AppId=SysVitalsSuite

AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion}

DefaultDirName={localappdata}\Programs\SysVitalsSuite
DefaultGroupName=SysVitals Suite

; Instalación sin privilegios de administrador.
PrivilegesRequired=lowest

; Aplicación Windows x64.
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible

; Datos del instalador.
OutputDir=Output
OutputBaseFilename=SysVitalsSuite-Setup-1.0.0

Compression=lzma2
SolidCompression=yes

WizardStyle=modern

; Icono del instalador.
SetupIconFile=..\PCCare.UI\Assets\Icons\SysVitalsSuite.ico

; Icono de desinstalación.
UninstallDisplayIcon={app}\{#MyAppExeName}

; No eliminar datos personales al desinstalar.
Uninstallable=yes

; Permitir cerrar la aplicación antes de actualizar.
CloseApplications=yes

[Languages]

Name: "spanish"; MessagesFile: "compiler:Languages\Spanish.isl"

[Tasks]

Name: "desktopicon"; \
    Description: "Crear acceso directo en el escritorio"; \
    GroupDescription: "Accesos directos:"; \
    Flags: unchecked

[Files]

; Copiamos todos los archivos publicados.
Source: "Publish\*"; \
    DestDir: "{app}"; \
    Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]

; Acceso directo del menú Inicio.
Name: "{autoprograms}\SysVitals Suite"; \
    Filename: "{app}\{#MyAppExeName}"; \
    WorkingDir: "{app}"

; Acceso directo opcional del escritorio.
Name: "{autodesktop}\SysVitals Suite"; \
    Filename: "{app}\{#MyAppExeName}"; \
    WorkingDir: "{app}"; \
    Tasks: desktopicon

[Run]

; Ofrecer iniciar la aplicación al terminar.
Filename: "{app}\{#MyAppExeName}"; \
    Description: "Iniciar SysVitals Suite"; \
    Flags: nowait postinstall skipifsilent