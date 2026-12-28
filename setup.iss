[Setup]
AppId=Viewfy.ImageViewer.x64
AppName=Viewfy
AppVersion=1.0.0.23
VersionInfoVersion=1.0.0.23
DefaultDirName={localappdata}\Programs\Viewfy
DefaultGroupName=Viewfy
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763
UninstallDisplayIcon={app}\Viewfy.exe
SetupIconFile=publish\Assets\Viewfy.ico
OutputBaseFilename=Viewfy-1.0.0.23-Setup-x64
OutputDir=outputs
Compression=lzma2/max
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
korean.RuntimePrompt=다음 필수 구성 요소만 Microsoft에서 다운로드하여 설치할까요? 추가 권한이 필요할 수 있습니다.
english.RuntimePrompt=Download and install only these missing components from Microsoft? Elevation may be required.
korean.RuntimeNeeded=다음 구성 요소가 필요합니다. 설치한 후 다시 시도하세요.
english.RuntimeNeeded=Install the following components and try again.
korean.RuntimeFailed=필수 구성 요소를 설치할 수 없습니다. 인터넷 연결을 확인하거나 Microsoft 공식 설치 파일을 사용한 뒤 다시 시도하세요.
english.RuntimeFailed=Could not install the prerequisites. Check your connection or install them from Microsoft and retry.
korean.RetryRestart=Windows를 다시 시작한 뒤 Viewfy 설치를 계속하세요.
english.RetryRestart=Restart Windows and run Viewfy Setup again.
korean.DetectError=현재 사용자의 Windows App Runtime을 확인할 수 없습니다. Windows PowerShell과 AppX 서비스를 확인하세요.
english.DetectError=Could not check Windows App Runtime for the current user. Check Windows PowerShell and AppX support.
korean.Light=Viewfy는 이미 설치된 .NET 10과 Windows App Runtime 1.8(x64)을 사용합니다. 누락된 경우에만 다운로드 여부를 묻습니다.
english.Light=Setup reuses .NET 10 and Windows App Runtime 1.8 (x64). You will be asked to download only missing components.
[Tasks]
Name: "menu"; Description: "{cm:Menu}"
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; Flags: unchecked
[Files]
Source: "publish\Viewfy.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "publish\Viewfy.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "publish\Viewfy.Native.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "publish\ViewfyMenu.dll"; DestDir: "{app}"; Flags: ignoreversion; Check: MenuNeedsCopy
Source: "publish\Viewfy.pri"; DestDir: "{app}"; Flags: ignoreversion
Source: "publish\Viewfy.deps.json"; DestDir: "{app}"; Flags: ignoreversion
Source: "publish\Viewfy.runtimeconfig.json"; DestDir: "{app}"; Flags: ignoreversion
Source: "publish\App.xbf"; DestDir: "{app}"; Flags: ignoreversion
Source: "publish\MainWindow.xbf"; DestDir: "{app}"; Flags: ignoreversion
Source: "publish\Assets\Viewfy.ico"; DestDir: "{app}\Assets"; Flags: ignoreversion
Source: "publish\Assets\Viewfy.png"; DestDir: "{app}\Assets"; Flags: ignoreversion
Source: "publish\Microsoft.WindowsAppRuntime.Bootstrap.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "publish\Microsoft.WindowsAppRuntime.Bootstrap.Net.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "publish\WinRT.Runtime.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "publish\Microsoft.Windows.SDK.NET.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "publish\Microsoft.WinUI.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "publish\Microsoft.InteractiveExperiences.Projection.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "publish\Microsoft.Windows.ApplicationModel.Resources.Projection.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "publish\Microsoft.Web.WebView2.Core.Projection.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "LICENSE"; DestDir: "{app}\Licenses"; DestName: "Viewfy.txt"; Flags: ignoreversion
Source: "native\LICENSE"; DestDir: "{app}\Licenses"; DestName: "voidImageViewer.txt"; Flags: ignoreversion
Source: "native\libwebp\COPYING"; DestDir: "{app}\Licenses"; DestName: "libwebp.txt"; Flags: ignoreversion
Source: "native\libwebp\PATENTS"; DestDir: "{app}\Licenses"; DestName: "libwebp-patents.txt"; Flags: ignoreversion
Source: "runtime-17.sha256"; Flags: dontcopy
[Registry]
Root: HKCU; Subkey: "Software\Classes\Applications\Viewfy.Native.exe"; ValueType: string; ValueName: "NoOpenWith"; ValueData: ""; Flags: uninsdeletevalue uninsdeletekeyifempty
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

var
  Downloads: TDownloadWizardPage;

const
  NetUrl = 'https://builds.dotnet.microsoft.com/dotnet/Runtime/10.0.16/dotnet-runtime-10.0.16-win-x64.exe';
  NetHash = '259da996c3c0a53e785602978964f4ded48eda3e108cef27b3b0c0d8d74befa1';
  WinUrl = 'https://download.microsoft.com/download/8eb5473d-5663-4337-a1ca-aa5030b9b194/WindowsAppRuntimeInstall-x64.exe';
  WinHash = '7c092e85fc1e3e7cb2bd7d549aaab03caf924131f15d9b20b1855457a98205aa';

function HasNet10: Boolean;
var
  Versions: TArrayOfString;
  I: Integer;
  Location: String;
begin
  Result := False;
  if not RegQueryStringValue(HKLM32, 'SOFTWARE\dotnet\Setup\InstalledVersions\x64',
    'InstallLocation', Location) then Location := ExpandConstant('{commonpf64}\dotnet');
  if not FileExists(AddBackslash(Location) + 'dotnet.exe') then exit;
  if RegGetValueNames(HKLM32, 'SOFTWARE\dotnet\Setup\InstalledVersions\x64\sharedfx\Microsoft.NETCore.App', Versions) then
    for I := 0 to GetArrayLength(Versions)-1 do
      if (Pos('10.0.', Versions[I]) = 1) and (StrToIntDef(Copy(Versions[I], 6, 10), -1) >= 0) and
         FileExists(AddBackslash(Location) + 'shared\Microsoft.NETCore.App\' + Versions[I] + '\coreclr.dll') then begin
        Result := True;
        exit;
      end;
end;

function HasWindowsRuntime: Boolean;
var
  Code: Integer;
  Args: String;
begin
  { Check the current user's x64 framework, including its minimum package version. }
  Args := '-NoLogo -NoProfile -NonInteractive -Command "try { ' +
    '$p = Get-AppxPackage -Name Microsoft.WindowsAppRuntime.1.8 -ErrorAction Stop | ' +
    'Where-Object { $_.PublisherId -eq ''8wekyb3d8bbwe'' -and $_.Architecture -eq ''X64'' ' +
    '-and $_.IsFramework -and $_.Status -eq ''Ok'' -and [version]$_.Version -ge [version]''8000.994.2142.0'' }; ' +
    'if ($p) {exit 0}; exit 1 } catch {exit 2}"';
  if not Exec(ExpandConstant('{sysnative}\WindowsPowerShell\v1.0\powershell.exe'),
    Args, '', SW_HIDE, ewWaitUntilTerminated, Code) or ((Code <> 0) and (Code <> 1)) then
    RaiseException(CustomMessage('DetectError'));
  Result := Code = 0;
end;

function DownloadProgress(const Url, FileName: String; const Progress, ProgressMax: Int64): Boolean;
begin
  Result := not Downloads.AbortedByUser;
end;

procedure InitializeWizard;
begin
  WizardForm.WelcomeLabel2.Caption := CustomMessage('Light');
  Downloads := CreateDownloadPage(SetupMessage(msgWizardPreparing), SetupMessage(msgPreparingDesc), @DownloadProgress);
end;

procedure InstallRuntime(const Name, Url, Hash, Exe, Args: String; var NeedsRestart: Boolean);
var
  Code: Integer;
begin
  Downloads.Clear;
  Downloads.Add(Url, Exe, Hash);
  Downloads.Show;
  try
    Downloads.Download;
  finally
    Downloads.Hide;
  end;
  if not Exec(ExpandConstant('{tmp}\') + Exe, Args, '', SW_HIDE, ewWaitUntilTerminated, Code) then
    RaiseException(Name + ': ' + SysErrorMessage(Code));
  if (Code = 3010) or (Code = 1641) then
    NeedsRestart := True
  else if Code <> 0 then
    RaiseException(Name + ': ' + IntToStr(Code));
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  NeedNet, NeedWin: Boolean;
  Missing: String;
begin
  Result := '';
  try
    NeedNet := not HasNet10;
    NeedWin := not HasWindowsRuntime;
    Log(Format('Missing shared runtimes: DotNet=%d WindowsAppRuntime=%d', [Ord(NeedNet), Ord(NeedWin)]));
    if not NeedNet and not NeedWin then exit;
    Missing := '';
    if NeedNet then Missing := Missing + #13#10 + '  .NET Runtime 10 (x64)';
    if NeedWin then Missing := Missing + #13#10 + '  Windows App Runtime 1.8 (x64)';
    if (not WizardSilent) and (MsgBox(CustomMessage('RuntimePrompt') + Missing,
       mbConfirmation, MB_YESNO or MB_DEFBUTTON2) <> IDYES) then begin
      Result := CustomMessage('RuntimeNeeded') + Missing;
      exit;
    end;
    if NeedNet then begin
      InstallRuntime('.NET 10', NetUrl, NetHash, 'Viewfy-DotNet10.exe', '/install /quiet /norestart', NeedsRestart);
      if NeedsRestart then begin Result := CustomMessage('RetryRestart'); exit; end;
      if not HasNet10 then RaiseException('.NET Runtime 10 x64');
    end;
    if NeedWin then begin
      InstallRuntime('Windows App Runtime 1.8', WinUrl, WinHash, 'Viewfy-AppRuntime18.exe', '--quiet', NeedsRestart);
      if NeedsRestart then begin Result := CustomMessage('RetryRestart'); exit; end;
      if not HasWindowsRuntime then RaiseException('Windows App Runtime 1.8 x64');
    end;
  except
    Result := CustomMessage('RuntimeFailed') + #13#10 + GetExceptionMessage;
  end;
end;

procedure RemoveBundledRuntime;
var
  Rows: TArrayOfString;
  I: Integer;
  Name, Target, Dir: String;
begin
  { Never remove by wildcard. Keep settings, unknown files and modified binaries. }
  if not FileExists(ExpandConstant('{app}\coreclr.dll')) and
     not FileExists(ExpandConstant('{app}\Microsoft.ui.xaml.dll')) then exit;
  ExtractTemporaryFile('runtime-17.sha256');
  if not LoadStringsFromFile(ExpandConstant('{tmp}\runtime-17.sha256'), Rows) then exit;
  for I := 0 to GetArrayLength(Rows)-1 do begin
    Name := Copy(Rows[I], 67, MaxInt);
    if (Name = '') or (Pos('..', Name) > 0) or (Pos(':', Name) > 0) or (Name[1] = '\') then continue;
    Target := ExpandConstant('{app}\') + Name;
    if not FileExists(Target) then continue;
    try
      if CompareText(GetSHA256OfFile(Target), Copy(Rows[I],1,64)) = 0 then begin
        if not DeleteFile(Target) then Log('Locked legacy file: ' + Name);
        Dir := ExtractFileDir(Target);
        if CompareText(Dir, ExpandConstant('{app}')) <> 0 then RemoveDir(Dir);
      end;
    except
      Log('Skipped legacy file: ' + Name + ': ' + GetExceptionMessage);
    end;
  end;
end;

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

{ Explorer can hold the existing DLL open while an association update runs. }
function MenuNeedsCopy: Boolean;
var
  FileName: String;
begin
  Result := True;
  FileName := ExpandConstant('{app}\ViewfyMenu.dll');
  if FileExists(FileName) then
    Result := CompareText(GetSHA256OfFile(FileName), '{#GetSHA256OfFile(SourcePath + "publish\ViewfyMenu.dll")}') <> 0;
end;

procedure UpgradeImageHandler(const Ext: String);
var
  ImageClass, History, AppExe, Engine, Value, Recent, Letter, Host, Removed: String;
  Names: TArrayOfString;
  I: Integer;
begin
  AppExe := ExpandConstant('{app}\Viewfy.exe');
  Engine := ExpandConstant('{app}\Viewfy.Native.exe');
  ImageClass := 'Software\Classes\Viewfy.' + Ext;
  { Only redirect commands installed by this copy. Leave UserChoice and extension defaults alone. }
  if RegQueryStringValue(HKCU, ImageClass + '\shell\open\command', '', Value) and
     (CompareText(Value, '"' + Engine + '" "%1"') = 0) then
    RegWriteStringValue(HKCU, ImageClass + '\shell\open\command', '', '"' + AppExe + '" "%1"');
  if RegQueryStringValue(HKCU, ImageClass + '\DefaultIcon', '', Value) and
     (CompareText(Value, Engine + ',0') = 0) then
    RegWriteStringValue(HKCU, ImageClass + '\DefaultIcon', '', AppExe + ',0');

  History := 'Software\Microsoft\Windows\CurrentVersion\Explorer\FileExts\.' + Ext + '\OpenWithList';
  if not RegGetValueNames(HKCU, History, Names) then exit;
  Host := '';
  for I := 0 to GetArrayLength(Names)-1 do
    if (Length(Names[I]) = 1) and RegQueryStringValue(HKCU, History, Names[I], Value) and
       (CompareText(Value, 'Viewfy.exe') = 0) then Host := Names[I];

  for I := 0 to GetArrayLength(Names)-1 do begin
    Letter := Names[I];
    if (Length(Letter) <> 1) or not RegQueryStringValue(HKCU, History, Letter, Value) or
       (CompareText(Value, 'Viewfy.Native.exe') <> 0) then continue;
    if Host = '' then begin
      if RegWriteStringValue(HKCU, History, Letter, 'Viewfy.exe') then Host := Letter;
    end else begin
      if RegQueryStringValue(HKCU, History, 'MRUList', Recent) then begin
        Removed := Recent;
        StringChangeEx(Removed, Letter, '', True);
        if (Pos(Host, Removed) = 0) and (Pos(Letter, Recent) > 0) then begin
          Removed := Recent;
          StringChangeEx(Removed, Letter, Host, True);
        end;
        if (Removed <> Recent) and not RegWriteStringValue(HKCU, History, 'MRUList', Removed) then continue;
      end;
      RegDeleteValue(HKCU, History, Letter);
    end;
  end;
end;

procedure UpgradeImageHandlers;
var
  Exts: TArrayOfString;
  I: Integer;
begin
  Exts := StringSplit('bmp,gif,ico,jpeg,jpg,png,tif,tiff,webp', [','], stExcludeEmpty);
  for I := 0 to GetArrayLength(Exts)-1 do UpgradeImageHandler(Exts[I]);
end;

procedure CurStepChanged(CurStep: TSetupStep);
begin
  if CurStep = ssPostInstall then begin
    UpgradeImageHandlers;
    RemoveBundledRuntime;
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
