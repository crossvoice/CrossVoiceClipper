; CrossVoice Clipper's Windows installer (S11.2, D174, D178, D179): Inno Setup 6.7, per user (no UAC), self-contained.
; Compiled by Build-Release.ps1, which passes the version and the published folder:
;   ISCC.exe /DAppVersion=0.21.0 /DSourceDir=<published app> /DOutputDir=<folder> clipper.iss
; The tests compile it again with /DTestBuild=1, a name and an AppId of their own, so their install never meets a real one.
; Saved as UTF-8 with a byte order mark (Inno reads a file without one as ANSI).

#ifndef AppVersion
  #error AppVersion is required (/DAppVersion=x.y.z)
#endif
; The file's version resource takes numbers only, so a pre-release (1.0.0-rc.1) gives 1.0.0 there (S11.6).
#if Pos("-", AppVersion) > 0
  #define NumericVersion Copy(AppVersion, 1, Pos("-", AppVersion) - 1)
#else
  #define NumericVersion AppVersion
#endif
#ifndef SourceDir
  #error SourceDir is required (/DSourceDir=<published app folder>)
#endif
#ifndef OutputDir
  #define OutputDir "."
#endif
#ifdef TestBuild
  #define AppName "CrossVoice Clipper Test"
  #define AppIdGuid "6821DCAD-1E58-4B86-A0DE-D49FF912B4FF"
  #define OutputName "CrossVoiceClipperTest-" + AppVersion + "-windows-x64-setup"
#else
  #define AppName "CrossVoice Clipper"
  ; Never change it: every version must find the same install (Engine: InstalledCopy.AppId).
  #define AppIdGuid "6821DCAD-1E58-4B86-A0DE-D49FF912B425"
  #define OutputName "CrossVoiceClipper-" + AppVersion + "-windows-x64-setup"
#endif
#define WebNameEs AppName + " en el navegador"
#define WebNameEn AppName + " in the browser"
#define Exe "CrossVoiceClipper.Desktop.exe"

[Setup]
AppId={{{#AppIdGuid}}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher=CrossVoice
AppCopyright=Copyright 2026 CrossVoice
VersionInfoVersion={#NumericVersion}
VersionInfoProductName={#AppName}
DefaultDirName={userpf}\{#AppName}
DisableDirPage=yes
DisableProgramGroupPage=yes
DisableWelcomePage=no
DisableReadyPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763
; 115 B (D178): always dark, on Clipper's surface color, with its own title bar.
WizardStyle=modern dark includetitlebar
WizardBackColor=#141416
WizardImageFile=assets\wizard-side-100.png,assets\wizard-side-125.png,assets\wizard-side-150.png,assets\wizard-side-200.png
WizardSmallImageFile=assets\wizard-small-100.png,assets\wizard-small-125.png,assets\wizard-small-150.png,assets\wizard-small-200.png
SetupIconFile=..\..\src\CrossVoiceClipper.Desktop\Assets\clipper.ico
UninstallDisplayIcon={app}\{#Exe}
UninstallDisplayName={#AppName}
; 116 A (D178): the license to read, nothing to accept.
InfoBeforeFile=..\..\LICENSE
OutputDir={#OutputDir}
OutputBaseFilename={#OutputName}
#ifdef Signed
; S11.4 (D189): Build-Release.ps1 -Sign passes the «clipper» sign tool (Sign-Files.ps1); the uninstaller is signed too.
SignTool=clipper
SignedUninstaller=yes
#endif
Compression=lzma2/max
SolidCompression=yes
; Clipper is closed by the script below (PrepareToInstall), which knows its windowless Host.
CloseApplications=no
RestartApplications=no
; D179: Windows' language on a first install; on an update, the language Clipper saved (it keeps «Inno Setup: Language»).
LanguageDetectionMethod=uilanguage
ShowLanguageDialog=no
UsePreviousLanguage=yes

[Languages]
; English first: Inno uses the first language when Windows' is neither.
Name: "en"; MessagesFile: "compiler:Default.isl"
Name: "es"; MessagesFile: "compiler:Languages\Spanish.isl"

[Messages]
en.WelcomeLabel1=Welcome to [name]
en.WelcomeLabel2=This wizard will install [name/ver] on your computer, for your user only: no administrator rights are needed.%n%nBoth ways to use it are installed, the desktop app and the browser version; you choose their shortcuts.%n%nClick Next to continue.
en.InfoBeforeLabel=License
en.InfoBeforeLabel2=[name] is free software under the Apache License 2.0. You may use, copy and modify it; whoever redistributes it must keep its notice (NOTICE).
en.WizardInfoBefore=License
en.InfoBeforeClickLabel=The license is also in the program's folder: LICENSE, NOTICE and THIRD-PARTY-NOTICES.txt.
en.FinishedHeadingLabel=[name] is installed
en.FinishedLabelNoIcons=[name] is installed on your computer.
en.FinishedLabel=[name] is installed on your computer. You will find it in the Start menu.%n%nThe first time, it asks for its language and your library's folder, and downloads its engine (about 3.5 GB).
es.WelcomeLabel1=Te damos la bienvenida a [name]
es.WelcomeLabel2=Este asistente instalará [name/ver] en tu equipo, solo para tu usuario: no hace falta ser administrador.%n%nSe instalan las dos formas de usarlo, la aplicación de escritorio y la versión del navegador; tú eliges sus accesos directos.%n%nPulsa Siguiente para continuar.
es.InfoBeforeLabel=Licencia
es.InfoBeforeLabel2=[name] es software libre con la licencia Apache 2.0. Puedes usarlo, copiarlo y modificarlo; quien lo redistribuya debe conservar su aviso (NOTICE).
es.WizardInfoBefore=Licencia
es.InfoBeforeClickLabel=La licencia también está en la carpeta del programa: LICENSE, NOTICE y THIRD-PARTY-NOTICES.txt.
es.WizardInstalling=Instalando
es.InstallingLabel=Espera mientras se instala [name] en tu equipo.
es.FinishedHeadingLabel=[name] está instalado
es.FinishedLabelNoIcons=[name] ya está en tu equipo.
es.FinishedLabel=[name] ya está en tu equipo. Lo encontrarás en el menú Inicio.%n%nLa primera vez te pedirá el idioma, la carpeta de tu biblioteca y descargará el motor (unos 3,5 GB).
es.ClickFinish=Pulsa Finalizar para salir del asistente.
es.ExitSetupTitle=Salir de la instalación
es.WizardPreparing=Preparando la instalación
es.PreparingDesc=Se está preparando la instalación de [name] en tu equipo.
es.CannotContinue=La instalación no puede continuar. Pulsa Cancelar para salir.
es.UninstallStatusLabel=Espera mientras se desinstala %1 de tu equipo.
es.UninstalledAll=%1 se desinstaló de tu equipo.
es.SetupAborted=La instalación no ha terminado.%n%nSoluciona el problema y vuelve a ejecutar el instalador.
es.ExitSetupMessage=La instalación no ha terminado. Si sales ahora, [name] no se instalará.%n%n¿Salir del asistente?

[CustomMessages]
; Clipper's uninstall window in both languages, whatever the uninstaller's (D179: the language Clipper saved last).
UninstallTitle_en=Uninstall — {#AppName}
UninstallAsk_en=Are you sure you want to uninstall {#AppName}?
UninstallLibText_en=Your library, with your projects and clips, is not deleted.
UninstallData_en=Also delete Clipper's data
UninstallDataNote_en=The engine and the models (13 to 37 GB), the settings and the project index. If you will install Clipper again, leave it unticked.
UninstallOpen_en={#AppName} is open; it will be closed.
UninstallButton_en=Uninstall
UninstallTitle_es=Desinstalar — {#AppName}
UninstallAsk_es=¿Seguro que quieres desinstalar {#AppName}?
UninstallLibText_es=Tu biblioteca, con tus proyectos y clips, no se borra.
UninstallData_es=Borrar también los datos de Clipper
UninstallDataNote_es=El motor y los modelos (de 13 a 37 GB), los ajustes y el índice de proyectos. Si vas a volver a instalar Clipper, déjalo sin marcar.
UninstallOpen_es={#AppName} está abierto; se cerrará.
UninstallButton_es=Desinstalar
UninstallCancel_en=Cancel
UninstallCancel_es=Cancelar
en.UseCaption=How do you want to use Clipper?
en.UseDescription=Both ways are installed; this chooses the shortcuts.
en.UseApp=In its window
en.UseAppNote=The Windows desktop app.
en.UseWeb=In the browser
en.UseWebNote=Clipper opens in a tab of your browser; the window is not used.
en.UseBoth=Both
en.UseBothNote=One shortcut for each.
en.UseDesktop=Also put the shortcuts on the desktop
en.WebName={#WebNameEn}
en.LaunchApp=Open {#AppName}
en.LaunchWeb=Open {#AppName} in the browser
en.WelcomeUpdate=This wizard will update {#AppName} to %1.%n%nIf it is open, it will be closed first. Your projects, your library and Clipper's data are not touched.%n%nClick Next to continue.
en.InstallingUpdate=Please wait while {#AppName} is updated to %1.
en.ClipperOpen={#AppName} is open. It will be closed to continue; your projects and your library are not touched.
en.ClipperStillOpen=Close {#AppName} and try again.
en.ClipperClosed={#AppName} was closed: the window and the browser version.
en.DataUntouched=Clipper's data and your library are not changed.
en.UninstallTitle=Uninstall — {#AppName}
en.UninstallAsk=Are you sure you want to uninstall {#AppName}?
en.UninstallLibText=Your library, with your projects and clips, is not deleted.
en.UninstallData=Also delete Clipper's data
en.UninstallDataNote=The engine and the models (13 to 37 GB), the settings and the project index. If you will install Clipper again, leave it unticked.
en.UninstallOpen={#AppName} is open; it will be closed.
en.UninstallButton=Uninstall
es.UseCaption=¿Cómo quieres usar Clipper?
es.UseDescription=Las dos formas se instalan; esto elige los accesos directos.
es.UseApp=En su ventana
es.UseAppNote=La aplicación de escritorio de Windows.
es.UseWeb=En el navegador
es.UseWebNote=Clipper se abre en una pestaña de tu navegador; la ventana no se usa.
es.UseBoth=Las dos
es.UseBothNote=Un acceso para cada una.
es.UseDesktop=Poner los accesos también en el escritorio
es.WebName={#WebNameEs}
es.LaunchApp=Abrir {#AppName}
es.LaunchWeb=Abrir {#AppName} en el navegador
es.WelcomeUpdate=Este asistente actualizará {#AppName} a la versión %1.%n%nSi está abierto, se cerrará antes. Tus proyectos, tu biblioteca y los datos de Clipper no se tocan.%n%nPulsa Siguiente para continuar.
es.InstallingUpdate=Espera mientras se actualiza {#AppName} a la versión %1.
es.ClipperOpen={#AppName} está abierto. Se cerrará para continuar; tus proyectos y tu biblioteca no se tocan.
es.ClipperStillOpen=Cierra {#AppName} y vuelve a intentarlo.
es.ClipperClosed={#AppName} se cerró: la ventana y la versión del navegador.
es.DataUntouched=Los datos de Clipper y tu biblioteca no se modifican.
es.UninstallTitle=Desinstalar — {#AppName}
es.UninstallAsk=¿Seguro que quieres desinstalar {#AppName}?
es.UninstallLibText=Tu biblioteca, con tus proyectos y clips, no se borra.
es.UninstallData=Borrar también los datos de Clipper
es.UninstallDataNote=El motor y los modelos (de 13 a 37 GB), los ajustes y el índice de proyectos. Si vas a volver a instalar Clipper, déjalo sin marcar.
es.UninstallOpen={#AppName} está abierto; se cerrará.
es.UninstallButton=Desinstalar

; I2: the other languages, their messages, their pages and their catalog folders (tools/release/installer_texts.py).
#include "installer-languages.iss"

[InstallDelete]
; A new version never mixes with an older one's web client, inference script or catalogs.
Type: filesandordirs; Name: "{app}\web"; Check: HoldsClipper
Type: filesandordirs; Name: "{app}\inference"; Check: HoldsClipper
Type: filesandordirs; Name: "{app}\es"; Check: HoldsClipper
Type: filesandordirs; Name: "{app}\Fonts"; Check: HoldsClipper
; The shortcuts are made again from this install's choices and language.
Type: files; Name: "{userprograms}\{#AppName}.lnk"
Type: files; Name: "{userdesktop}\{#AppName}.lnk"
Type: files; Name: "{userdesktop}\{#WebNameEs}.lnk"
Type: files; Name: "{userdesktop}\{#WebNameEn}.lnk"
Type: files; Name: "{userprograms}\{#WebNameEs}.lnk"
Type: files; Name: "{userprograms}\{#WebNameEn}.lnk"

[Files]
Source: "{#SourceDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
; 117 B (D181): the shortcuts of the way chosen, in the Start menu and, when ticked, on the desktop.
Name: "{userprograms}\{#AppName}"; Filename: "{app}\{#Exe}"; WorkingDir: "{app}"; Comment: "{#AppName}"; Check: WantsApp
Name: "{userdesktop}\{#AppName}"; Filename: "{app}\{#Exe}"; WorkingDir: "{app}"; Comment: "{#AppName}"; Check: WantsAppOnDesktop
Name: "{userprograms}\{cm:WebName}"; Filename: "{app}\{#Exe}"; Parameters: "--web"; WorkingDir: "{app}"; Comment: "{#AppName}"; Check: WantsWeb
Name: "{userdesktop}\{cm:WebName}"; Filename: "{app}\{#Exe}"; Parameters: "--web"; WorkingDir: "{app}"; Comment: "{#AppName}"; Check: WantsWebOnDesktop

[Run]
; 119 A (D178).
; With «En el navegador» alone, the one checkbox opens the browser version.
Filename: "{app}\{#Exe}"; Description: "{cm:LaunchApp}"; Flags: postinstall nowait skipifsilent; Check: WantsApp
Filename: "{app}\{#Exe}"; Parameters: "--web"; Description: "{cm:LaunchWeb}"; Flags: postinstall nowait skipifsilent; Check: OpensWebOnly

[UninstallDelete]
; What Python writes beside the inference script; the program folder then empties and goes.
Type: filesandordirs; Name: "{app}\inference\__pycache__"
Type: filesandordirs; Name: "{app}\inference\mossformer2_se\__pycache__"

[Code]
const
  UninstallKeyPath = 'Software\Microsoft\Windows\CurrentVersion\Uninstall\{{#AppIdGuid}}_is1';
  CloseWaitMs = 20000;

var
  ClosedClipper: Boolean;
  RemoveData: Boolean;
  StatusNote: TNewStaticText;
  UsePage: TWizardPage;
  UseApp, UseWeb, UseBoth: TNewRadioButton;
  UseDesktop: TNewCheckBox;
  { 'app', 'web' or 'both' and the desktop choice; silent installs take /MODE= and /NODESKTOP. }
  Mode: String;
  OnDesktop: Boolean;

function HasParam(Name: String): Boolean;
var
  I: Integer;
begin
  Result := False;
  for I := 1 to ParamCount do
    if CompareText(ParamStr(I), Name) = 0 then Result := True;
end;

{ Whether the install folder already holds Clipper, so its subfolders are Clipper's to empty. }
function HoldsClipper(): Boolean;
begin
  Result := FileExists(ExpandConstant('{app}\{#Exe}'));
end;

function IsUpdate(): Boolean;
begin
  Result := RegKeyExists(HKEY_CURRENT_USER, UninstallKeyPath);
end;

{ The Desktop and Host processes that run from this install's folder, never a copy elsewhere (a candidate folder). }
function ClipperProcesses(Folder, Exe: String): TArrayOfString;
var
  Locator, Service, Items, Item: Variant;
  I, N: Integer;
  Path: String;
begin
  SetArrayLength(Result, 0);
  Folder := AddBackslash(Folder);
  try
    Locator := CreateOleObject('WbemScripting.SWbemLocator');
    Service := Locator.ConnectServer('.', 'root\CIMV2');
    if Exe = '' then
      Items := Service.ExecQuery('SELECT ProcessId, ExecutablePath FROM Win32_Process WHERE Name = ''CrossVoiceClipper.Desktop.exe'' OR Name = ''CrossVoiceClipper.Host.exe''')
    else
      Items := Service.ExecQuery('SELECT ProcessId, ExecutablePath FROM Win32_Process WHERE Name = ''' + Exe + '''');
    N := 0;
    for I := 0 to Items.Count - 1 do
    begin
      Item := Items.ItemIndex(I);
      if not VarIsNull(Item.ExecutablePath) then
      begin
        Path := Item.ExecutablePath;
        if CompareText(Copy(Path, 1, Length(Folder)), Folder) = 0 then
        begin
          SetArrayLength(Result, N + 1);
          Result[N] := IntToStr(Item.ProcessId);
          N := N + 1;
        end;
      end;
    end;
  except
    Log('Clipper processes could not be listed: ' + GetExceptionMessage);
  end;
end;

function TaskKill(Args: String): Integer;
begin
  if not Exec(ExpandConstant('{sys}\taskkill.exe'), Args, '', SW_HIDE, ewWaitUntilTerminated, Result) then Result := -1;
end;

{ Asks the Desktop windows to close (each one's Host stops with it) and waits up to 20 s. A Desktop that is still open (a clip draft
  asks before closing) is ended only when Force is set, that is in a silent setup with nobody to answer it; otherwise nothing more is
  done and the setup says to close Clipper. Then the Hosts left, which have no window (the browser version's), are ended; the Host's
  job object ends the inference process and llama-server with it. Returns whether nothing is left running. }
function CloseClipper(Folder: String; Force: Boolean): Boolean;
var
  Pids: TArrayOfString;
  I, Waited, Forced: Integer;
begin
  Result := True;
  if GetArrayLength(ClipperProcesses(Folder, '')) = 0 then exit;
  Forced := 0;
  Pids := ClipperProcesses(Folder, 'CrossVoiceClipper.Desktop.exe');
  if GetArrayLength(Pids) > 0 then
  begin
    for I := 0 to GetArrayLength(Pids) - 1 do TaskKill('/PID ' + Pids[I]);
    Waited := 0;
    while (GetArrayLength(ClipperProcesses(Folder, 'CrossVoiceClipper.Desktop.exe')) > 0) and (Waited < CloseWaitMs) do
    begin
      Sleep(500);
      Waited := Waited + 500;
    end;
    Pids := ClipperProcesses(Folder, 'CrossVoiceClipper.Desktop.exe');
    if GetArrayLength(Pids) > 0 then
    begin
      if not Force then
      begin
        Log('Clipper''s window did not close; nothing was ended');
        Result := False;
        exit;
      end;
      for I := 0 to GetArrayLength(Pids) - 1 do TaskKill('/F /T /PID ' + Pids[I]);
      Forced := Forced + GetArrayLength(Pids);
    end;
    { A Desktop's own Host stops with it in a moment. }
    Waited := 0;
    while (GetArrayLength(ClipperProcesses(Folder, 'CrossVoiceClipper.Host.exe')) > 0) and (Waited < 5000) do
    begin
      Sleep(500);
      Waited := Waited + 500;
    end;
  end;
  Pids := ClipperProcesses(Folder, 'CrossVoiceClipper.Host.exe');
  for I := 0 to GetArrayLength(Pids) - 1 do TaskKill('/F /T /PID ' + Pids[I]);
  Forced := Forced + GetArrayLength(Pids);
  Sleep(1000);
  Result := GetArrayLength(ClipperProcesses(Folder, '')) = 0;
  if Result then
  begin
    ClosedClipper := True;
    Log('Clipper closed: ' + IntToStr(Forced) + ' process(es) ended by force');
  end
  else
    Log('Clipper could not be closed');
end;

function WantsApp(): Boolean;
begin
  Result := Mode <> 'web';
end;

function WantsWeb(): Boolean;
begin
  Result := Mode <> 'app';
end;

function WantsAppOnDesktop(): Boolean;
begin
  Result := WantsApp() and OnDesktop;
end;

function WantsWebOnDesktop(): Boolean;
begin
  Result := WantsWeb() and OnDesktop;
end;

function OpensWebOnly(): Boolean;
begin
  Result := Mode = 'web';
end;

function UseRadio(Caption, Note: String; Top: Integer; var Bottom: Integer): TNewRadioButton;
var
  Text: TNewStaticText;
begin
  Result := TNewRadioButton.Create(UsePage);
  Result.Parent := UsePage.Surface;
  Result.Left := 0;
  Result.Top := Top;
  Result.Width := UsePage.SurfaceWidth;
  Result.Height := ScaleY(20);
  Result.Caption := Caption;
  Text := TNewStaticText.Create(UsePage);
  Text.Parent := UsePage.Surface;
  Text.Left := ScaleX(20);
  Text.Top := Top + Result.Height;
  Text.Width := UsePage.SurfaceWidth - ScaleX(20);
  Text.AutoSize := False;
  Text.WordWrap := True;
  Text.Height := ScaleY(18);
  Text.Caption := Note;
  Text.Font.Color := clGrayText;
  Bottom := Text.Top + Text.Height + ScaleY(10);
end;

{ 117 B (D181): «¿Cómo quieres usar Clipper?», after the license; an update starts from the previous choice. }
procedure CreateUsePage();
var
  Y: Integer;
  Line: TBevel;
begin
  Mode := LowerCase(ExpandConstant('{param:MODE|}'));
  if (Mode <> 'app') and (Mode <> 'web') and (Mode <> 'both') then Mode := GetPreviousData('Mode', 'app');
  if (Mode <> 'app') and (Mode <> 'web') and (Mode <> 'both') then Mode := 'app';
  OnDesktop := GetPreviousData('Desktop', '1') = '1';
  if HasParam('/NODESKTOP') then OnDesktop := False;
  UsePage := CreateCustomPage(wpInfoBefore, CustomMessage('UseCaption'), CustomMessage('UseDescription'));
  Y := ScaleY(4);
  UseApp := UseRadio(CustomMessage('UseApp'), CustomMessage('UseAppNote'), Y, Y);
  UseWeb := UseRadio(CustomMessage('UseWeb'), CustomMessage('UseWebNote'), Y, Y);
  UseBoth := UseRadio(CustomMessage('UseBoth'), CustomMessage('UseBothNote'), Y, Y);
  Line := TBevel.Create(UsePage);
  Line.Parent := UsePage.Surface;
  Line.Shape := bsTopLine;
  Line.Left := 0;
  Line.Top := Y;
  Line.Width := UsePage.SurfaceWidth;
  Line.Height := ScaleY(2);
  UseDesktop := TNewCheckBox.Create(UsePage);
  UseDesktop.Parent := UsePage.Surface;
  UseDesktop.Left := 0;
  UseDesktop.Top := Y + ScaleY(10);
  UseDesktop.Width := UsePage.SurfaceWidth;
  UseDesktop.Height := ScaleY(20);
  UseDesktop.Caption := CustomMessage('UseDesktop');
  UseApp.Checked := Mode = 'app';
  UseWeb.Checked := Mode = 'web';
  UseBoth.Checked := Mode = 'both';
  UseDesktop.Checked := OnDesktop;
end;

function NextButtonClick(CurPageID: Integer): Boolean;
begin
  Result := True;
  if CurPageID = UsePage.ID then
  begin
    if UseWeb.Checked then Mode := 'web'
    else if UseBoth.Checked then Mode := 'both'
    else Mode := 'app';
    OnDesktop := UseDesktop.Checked;
  end;
end;

procedure RegisterPreviousData(PreviousDataKey: Integer);
begin
  SetPreviousData(PreviousDataKey, 'Mode', Mode);
  if OnDesktop then SetPreviousData(PreviousDataKey, 'Desktop', '1') else SetPreviousData(PreviousDataKey, 'Desktop', '0');
end;

procedure InitializeWizard();
begin
  if IsUpdate() then
    WizardForm.WelcomeLabel2.Caption := FmtMessage(CustomMessage('WelcomeUpdate'), ['{#AppVersion}']);
  CreateUsePage();
  StatusNote := TNewStaticText.Create(WizardForm);
  StatusNote.Parent := WizardForm.InstallingPage;
  StatusNote.Left := WizardForm.ProgressGauge.Left;
  StatusNote.Top := WizardForm.ProgressGauge.Top + WizardForm.ProgressGauge.Height + ScaleY(18);
  StatusNote.Width := WizardForm.ProgressGauge.Width;
  StatusNote.AutoSize := False;
  StatusNote.WordWrap := True;
  StatusNote.Height := ScaleY(60);
  StatusNote.Caption := '';
end;

function ShouldSkipPage(PageID: Integer): Boolean;
begin
  { 116 A: the license once; an update goes straight on. }
  Result := (PageID = wpInfoBefore) and IsUpdate();
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  Folder: String;
begin
  Result := '';
  Folder := ExpandConstant('{app}');
  if GetArrayLength(ClipperProcesses(Folder, '')) = 0 then exit;
  { A silent install closes it without asking (there is nobody to ask). }
  if not WizardSilent() then
    if MsgBox(CustomMessage('ClipperOpen'), mbConfirmation, MB_OKCANCEL) <> IDOK then
    begin
      Result := CustomMessage('ClipperStillOpen');
      exit;
    end;
  if not CloseClipper(Folder, WizardSilent()) then Result := CustomMessage('ClipperStillOpen');
end;

procedure CurPageChanged(CurPageID: Integer);
begin
  if CurPageID = wpInstalling then
  begin
    { 118 B (D178): an update says that Clipper was closed and that nothing of the user's is touched. }
    if IsUpdate() then
    begin
      WizardForm.PageDescriptionLabel.Caption := FmtMessage(CustomMessage('InstallingUpdate'), ['{#AppVersion}']);
      if ClosedClipper then
        StatusNote.Caption := CustomMessage('ClipperClosed') + #13#10 + CustomMessage('DataUntouched')
      else
        StatusNote.Caption := CustomMessage('DataUntouched');
    end;
  end;
end;

procedure CurStepChanged(CurStep: TSetupStep);
begin
  { 120 B: Windows' «Uninstall» runs the uninstaller with Clipper's own confirmation (one window, no second question). }
  if CurStep = ssDone then
    RegWriteStringValue(HKEY_CURRENT_USER, UninstallKeyPath, 'UninstallString',
      '"' + ExpandConstant('{uninstallexe}') + '" /SILENT /CLIPPERUI');
end;

{ ------------------------------------------------------------------ uninstall }

{ 120 B (D178): Clipper's confirmation with the unticked data checkbox. Returns False when cancelled. }
function UninstallText(Key: String): String;
var
  Language: String;
begin
  if not RegQueryStringValue(HKEY_CURRENT_USER, UninstallKeyPath, 'Inno Setup: Language', Language) then Language := '';
  { I2: any language the installer has (installer-languages.iss); another value, the installer's own. }
  if Pos(',' + Language + ',', '{#InstallerLanguages}') = 0 then Language := ActiveLanguage();
  Result := CustomMessage(Key + '_' + Language);
end;

function ConfirmUninstall(Running: Boolean): Boolean;
var
  Form: TSetupForm;
  Ask, LibText, Note, OpenNote: TNewStaticText;
  DataBox: TNewCheckBox;
  Ok, Cancel: TNewButton;
  Y: Integer;
begin
  Form := CreateCustomForm(ScaleX(460), ScaleY(220), False, True);
  try
    Form.Caption := UninstallText('UninstallTitle');
    Ask := TNewStaticText.Create(Form);
    Ask.Parent := Form;
    Ask.Left := ScaleX(20);
    Ask.Top := ScaleY(18);
    Ask.Width := Form.ClientWidth - ScaleX(40);
    Ask.AutoSize := False;
    Ask.WordWrap := True;
    Ask.Height := ScaleY(20);
    Ask.Font.Style := [fsBold];
    Ask.Caption := UninstallText('UninstallAsk');
    LibText := TNewStaticText.Create(Form);
    LibText.Parent := Form;
    LibText.Left := Ask.Left;
    LibText.Top := Ask.Top + Ask.Height + ScaleY(4);
    LibText.Width := Ask.Width;
    LibText.AutoSize := False;
    LibText.WordWrap := True;
    LibText.Height := ScaleY(20);
    LibText.Caption := UninstallText('UninstallLibText');
    Y := LibText.Top + LibText.Height + ScaleY(14);
    DataBox := TNewCheckBox.Create(Form);
    DataBox.Parent := Form;
    DataBox.Left := Ask.Left;
    DataBox.Top := Y;
    DataBox.Width := Ask.Width;
    DataBox.Height := ScaleY(20);
    DataBox.Caption := UninstallText('UninstallData');
    DataBox.Checked := False;
    Note := TNewStaticText.Create(Form);
    Note.Parent := Form;
    Note.Left := Ask.Left + ScaleX(20);
    Note.Top := Y + DataBox.Height + ScaleY(2);
    Note.Width := Ask.Width - ScaleX(20);
    Note.AutoSize := False;
    Note.WordWrap := True;
    Note.Height := ScaleY(34);
    Note.Caption := UninstallText('UninstallDataNote');
    Y := Note.Top + Note.Height + ScaleY(8);
    if Running then
    begin
      OpenNote := TNewStaticText.Create(Form);
      OpenNote.Parent := Form;
      OpenNote.Left := Ask.Left;
      OpenNote.Top := Y;
      OpenNote.Width := Ask.Width;
      OpenNote.AutoSize := False;
      OpenNote.Height := ScaleY(18);
      OpenNote.Caption := UninstallText('UninstallOpen');
      Y := Y + OpenNote.Height + ScaleY(6);
    end;
    Ok := TNewButton.Create(Form);
    Ok.Parent := Form;
    Ok.Width := ScaleX(96);
    Ok.Height := ScaleY(26);
    Cancel := TNewButton.Create(Form);
    Cancel.Parent := Form;
    Cancel.Width := Ok.Width;
    Cancel.Height := Ok.Height;
    Form.ClientHeight := Y + ScaleY(14) + Ok.Height + ScaleY(14);
    Cancel.Left := Form.ClientWidth - ScaleX(16) - Cancel.Width;
    Ok.Left := Cancel.Left - ScaleX(10) - Ok.Width;
    Ok.Top := Form.ClientHeight - ScaleY(14) - Ok.Height;
    Cancel.Top := Ok.Top;
    Ok.Caption := UninstallText('UninstallButton');
    Ok.ModalResult := mrOk;
    Ok.Default := True;
    Cancel.Caption := UninstallText('UninstallCancel');
    Cancel.ModalResult := mrCancel;
    Cancel.Cancel := True;
    Form.ActiveControl := Ok;
    Result := Form.ShowModal() = mrOk;
    RemoveData := Result and DataBox.Checked;
  finally
    Form.Free();
  end;
end;

function InitializeUninstall(): Boolean;
var
  Folder: String;
begin
  Result := True;
  Folder := ExpandConstant('{app}');
  RemoveData := HasParam('/REMOVEDATA');
  { Windows' «Uninstall» passes /CLIPPERUI with /SILENT; a silent uninstall without it (scripts, the tests) asks nothing. }
  if HasParam('/CLIPPERUI') or not UninstallSilent() then
    Result := ConfirmUninstall(GetArrayLength(ClipperProcesses(Folder, '')) > 0);
  if Result then
    if not CloseClipper(Folder, UninstallSilent() and not HasParam('/CLIPPERUI')) then
    begin
      if not UninstallSilent() or HasParam('/CLIPPERUI') then MsgBox(CustomMessage('ClipperStillOpen'), mbError, MB_OK);
      Result := False;
    end;
end;

{ The data folder Clipper uses: CROSSVOICE_CLIPPER_DATA when it is set to a full path, else %LOCALAPPDATA%\CrossVoiceClipper. }
function DataFolder(): String;
begin
  Result := GetEnv('CROSSVOICE_CLIPPER_DATA');
  if Result = '' then
    Result := ExpandConstant('{localappdata}\CrossVoiceClipper')
  else if not ((Length(Result) > 2) and ((Copy(Result, 2, 2) = ':\') or (Copy(Result, 1, 2) = '\\'))) then
    Result := '';
end;

{ Only what Clipper creates there goes; anything else (a library someone placed inside) stays, and so does the folder then. }
procedure RemoveClipperData();
var
  Folder: String;
begin
  Folder := RemoveBackslashUnlessRoot(DataFolder());
  if (Folder = '') or not DirExists(Folder) then exit;
  { A drive root, or a folder without Clipper's database, is not removed: its «models» or «work» could be someone else's. }
  if (ExtractFileDir(Folder) = Folder) or (Length(Folder) <= 3) or not FileExists(Folder + '\clipper.db') then
  begin
    Log('Not Clipper''s data folder, nothing removed: ' + Folder);
    exit;
  end;
  Log('Removing Clipper''s data in ' + Folder);
  DelTree(Folder + '\models', True, True, True);
  DelTree(Folder + '\work', True, True, True);
  DelTree(Folder + '\diagnostics', True, True, True);
  DeleteFile(Folder + '\clipper.db');
  DeleteFile(Folder + '\clipper.db-wal');
  DeleteFile(Folder + '\clipper.db-shm');
  DeleteFile(Folder + '\clipper.db-journal');
  DeleteFile(Folder + '\desktop.json');
  DeleteFile(Folder + '\host.lock');
  DeleteFile(Folder + '\host.json');
  DeleteFile(Folder + '\library-move.json');
  DeleteFile(Folder + '\library-move.json.tmp');
  RemoveDir(Folder);
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if (CurUninstallStep = usPostUninstall) and RemoveData then RemoveClipperData();
end;
