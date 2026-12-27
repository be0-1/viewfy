# Viewfy

Windows에서 사진과 애니메이션을 열고, 같은 폴더의 이미지를 앞뒤로 넘겨 볼 수 있는 이미지 뷰어입니다. 탐색기에서 이미지 파일을 우클릭하면 미리보기를 확인하고 Viewfy로 바로 열 수 있습니다.

**[Windows x64 설치 파일 다운로드](https://github.com/be0-1/Viewfy/releases/download/v1.0.0.17/Viewfy-1.0.0.17-Setup-x64.exe)** · [릴리스 노트](https://github.com/be0-1/Viewfy/releases/latest)

![Viewfy에서 Lake.png를 연 화면. 하단에 파일 경로와 이미지 크기, 용량이 표시됩니다.](docs/images/viewfy.jpg)

## 사용법

- **이미지 열기** — 파일이나 폴더를 빈 창에 끌어다 놓거나 파일 메뉴에서 엽니다.
- **창 크기** — 보기 → 창 크기 → 자동 맞춤(`Alt+4`)으로 큰 사진을 화면에 맞춥니다. 다음 실행 때는 마지막 일반 창의 위치와 크기를 복원합니다.
- **전체 화면** — 이미지를 더블클릭합니다. 전체 화면에서 이미지를 드래그하거나 `Esc`를 누르면 원래 창으로 돌아갑니다.
- **탐색기 미리보기** — 설치할 때 탐색기 메뉴 추가를 선택하거나 보기 메뉴에서 켭니다. 보기 → 옵션 → 보기에서 ‘컨텍스트 메뉴에 미리보기 표시’를 해제하면 열기 명령만 남습니다. Windows 11에서는 우클릭 후 ‘더 많은 옵션 표시’에서 찾을 수 있습니다.

## 빌드

.NET 10 SDK, Visual Studio C++ x64(v145), Windows SDK 환경에서 PowerShell로 ./build.ps1 실행.
SDK를 별도로 풀어둔 경우 ./build.ps1 -SdkRoot <10.0.26100.0의 Include, Lib, bin이 있는 경로> 사용.
실행 파일은 bin/Release/net10.0-windows10.0.26100.0/win-x64/Viewfy.exe 입니다.

### 설치 파일 만들기

Release 빌드 후 다음 명령으로 .NET 런타임을 포함한 배포 폴더를 만듭니다. Inno Setup 6에 한국어 언어 파일이 필요합니다.

```powershell
dotnet publish Viewfy.csproj -c Release -r win-x64 --self-contained true -o publish
ISCC.exe setup.iss
```

배포 폴더에 WinUI 리소스(`Viewfy.pri`, `App.xbf`, `MainWindow.xbf`)와 x64 Visual C++ 런타임을 포함하세요.

## 출처

voidtools/voidImageViewer의 로컬 수정본을 native에 보존했습니다. native/LICENSE와 native/libwebp/COPYING 및 PATENTS를 참조하세요. 신규 코드는 루트 LICENSE를 따릅니다. 개인 설정 Viewfy.ini는 Git에서 제외합니다.
