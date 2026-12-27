param([string]$Toolset = 'v145', [string]$SdkRoot)
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$vs = & "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe" -latest -products * -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath
$opts = @('/p:Configuration=Release', '/p:Platform=x64', "/p:PlatformToolset=$Toolset")
if ($SdkRoot) {
    $ver = '10.0.26100.0'
    $i = "$SdkRoot\Include\$ver"
    $l = "$SdkRoot\Lib\$ver"
    $t = (Get-ChildItem "$vs\VC\Tools\MSVC" -Directory | Sort-Object Name -Descending | Select-Object -First 1).FullName
    $env:Path = "$SdkRoot\bin\$ver\x64;$env:Path"
    $opts += @("/p:WindowsSdkDir=$SdkRoot\", "/p:UniversalCRTSdkDir=$SdkRoot\", "/p:UCRTVersion=$ver", "/p:WindowsTargetPlatformVersion=$ver", '/p:WindowsSDKInstalled=true', '/p:WindowsSDK_Desktop_Support=true', "/p:IncludePath=$t\include%3B$i\ucrt%3B$i\um%3B$i\shared%3B$i\winrt", "/p:LibraryPath=$t\lib\x64%3B$l\um\x64%3B$l\ucrt\x64")
}
& "$vs\MSBuild\Current\Bin\MSBuild.exe" native/vs2019/voidImageViewer.vcxproj @opts /m /v:minimal
if ($LASTEXITCODE) { throw 'Native build failed' }
# Explorer loads this DLL in its own x64 process.
if (!$SdkRoot) {
    $SdkRoot = (Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\Windows Kits\Installed Roots').KitsRoot10
    $ver = (Get-ChildItem "$SdkRoot\Include" -Directory | Where-Object {Test-Path "$($_.FullName)\um\ShlObj.h"} | Sort-Object Name -Descending | Select-Object -First 1).Name
    $i = "$SdkRoot\Include\$ver"
    $l = "$SdkRoot\Lib\$ver"
    $t = (Get-ChildItem "$vs\VC\Tools\MSVC" -Directory | Sort-Object Name -Descending | Select-Object -First 1).FullName
}
$menu = 'native\vs2019\x64\Release\ViewfyMenu'
& "$t\bin\Hostx64\x64\cl.exe" /nologo /LD /O2 /MT /EHsc /std:c++17 /utf-8 "/I$t\include" "/I$i\ucrt" "/I$i\um" "/I$i\shared" "/Fo$menu.obj" "/Fe$menu.dll" native\ViewfyMenu.cpp /link "/EXPORT:DllGetClassObject,PRIVATE" "/EXPORT:DllCanUnloadNow,PRIVATE" "/LIBPATH:$t\lib\x64" "/LIBPATH:$l\um\x64" "/LIBPATH:$l\ucrt\x64" user32.lib shell32.lib ole32.lib gdi32.lib uuid.lib msimg32.lib shcore.lib
if ($LASTEXITCODE) { throw 'Explorer menu build failed' }
dotnet build Viewfy.csproj -c Release
if ($LASTEXITCODE) { throw 'WinUI build failed' }
