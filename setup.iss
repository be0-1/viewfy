[Setup]
AppId=Viewfy.ImageViewer.x64
AppName=Viewfy
AppVersion=1.0.0.17
VersionInfoVersion=1.0.0.17
DefaultDirName={localappdata}\Programs\Viewfy
DefaultGroupName=Viewfy
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763
UninstallDisplayIcon={app}\Viewfy.exe
SetupIconFile=publish\Assets\Viewfy.ico
OutputBaseFilename=Viewfy-1.0.0.17-Setup-x64
OutputDir=outputs
Compression=lzma2/normal
SolidCompression=yes
WizardStyle=modern
DisableProgramGroupPage=yes
DisableWelcomePage=no
ChangesAssociations=yes
CloseApplications=no
RestartApplications=no
UsePreviousTasks=yes
[Languages]
Name: "korean"; MessagesFile: "compiler:Languages\Korean.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"
[CustomMessages]
korean.Menu=이미지 우클릭 메뉴에 ‘Viewfy로 보기’ 추가
english.Menu=Add Viewfy to the classic image context menu
[Tasks]
Name: "menu"; Description: "{cm:Menu}"
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; Flags: unchecked
[Files]
Source: "publish\*"; DestDir: "{app}"; Excludes: "*.pdb,*.ini,*.window,*.before-fit,*.before-center"; Flags: ignoreversion recursesubdirs
[Icons]
Name: "{autoprograms}\Viewfy"; Filename: "{app}\Viewfy.exe"; WorkingDir: "{app}"
Name: "{autodesktop}\Viewfy"; Filename: "{app}\Viewfy.exe"; WorkingDir: "{app}"; Tasks: desktopicon
[Run]
Filename: "{app}\Viewfy.exe"; Description: "{cm:LaunchProgram,Viewfy}"; Flags: nowait postinstall skipifsilent
[Code]
const
  Handler = 'Software\Classes\SystemFileAssociations\image\shellex\ContextMenuHandlers\Viewfy.View';
  ClassID = '{6573AA7C-B705-4B2F-810F-EDF969493E44}';
  ClassKey = 'Software\Classes\CLSID\' + ClassID;
  Server = ClassKey + '\InprocServer32';

procedure RemoveOwnMenu;
var
  CurrentDll, CurrentId: String;
begin
  if RegQueryStringValue(HKCU, Server, '', CurrentDll) and
     (CompareText(CurrentDll, ExpandConstant('{app}\ViewfyMenu.dll')) = 0) then begin
    if RegQueryStringValue(HKCU, Handler, '', CurrentId) and
       (CompareText(CurrentId, ClassID) = 0) then begin
      RegDeleteValue(HKCU, Handler, 'ShowPreview');
      RegDeleteValue(HKCU, Handler, '');
      RegDeleteKeyIfEmpty(HKCU, Handler);
    end;
    RegDeleteValue(HKCU, Server, '');
    RegDeleteValue(HKCU, Server, 'ThreadingModel');
    RegDeleteKeyIfEmpty(HKCU, Server);
    RegDeleteKeyIfEmpty(HKCU, ClassKey);
  end;
end;

procedure CurStepChanged(CurStep: TSetupStep);
begin
  if CurStep = ssPostInstall then begin
    if WizardIsTaskSelected('menu') then begin
      if not RegWriteStringValue(HKCU, Server, '', ExpandConstant('{app}\ViewfyMenu.dll')) or
         not RegWriteStringValue(HKCU, Server, 'ThreadingModel', 'Apartment') or
         not RegWriteStringValue(HKCU, Handler, '', ClassID) then
        RaiseException('ViewfyMenu.dll: ' + SysErrorMessage(DLLGetLastError));
    end else
      RemoveOwnMenu;
  end;
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if CurUninstallStep = usUninstall then RemoveOwnMenu;
end;


