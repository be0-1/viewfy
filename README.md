# Viewfy

Windows에서 사진과 애니메이션을 열고, 같은 폴더의 이미지를 앞뒤로 넘겨 볼 수 있는 이미지 뷰어입니다. 탐색기에서 이미지 파일을 우클릭하면 미리보기를 확인하고 Viewfy로 바로 열 수 있습니다.

**[Windows x64 설치 파일 다운로드](https://github.com/be0-1/Viewfy/releases/download/v1.0.0.23/Viewfy-1.0.0.23-Setup-x64.exe)** · [릴리스 노트](https://github.com/be0-1/Viewfy/releases/latest)

![Viewfy에서 Lake.png를 연 화면. 하단에 파일 경로와 이미지 크기, 용량이 표시됩니다.](docs/images/viewfy.jpg)

## 설치

[Windows x64용 설치 파일](https://github.com/be0-1/Viewfy/releases/download/v1.0.0.23/Viewfy-1.0.0.23-Setup-x64.exe)을 실행합니다. Viewfy는 PC에 설치된 **.NET Runtime 10 x64**와 **Windows App Runtime 1.8 x64**를 공유합니다. 둘 다 있으면 추가 다운로드가 없습니다. 빠진 구성 요소가 있을 때만 설치 마법사에서 목록을 확인하고 Microsoft에서 받을 수 있습니다. 처음 설치할 때는 인터넷 연결이나 관리자 승인이 필요할 수 있습니다.

- 이미 두 런타임이 있다면 Viewfy 설치 파일만 받으면 됩니다. 앱 실행 파일과 라이브러리 등 19개 파일, 라이선스 문서 4개가 포함됩니다.
- 오프라인 PC에는 [.NET 10 Runtime](https://dotnet.microsoft.com/download/dotnet/10.0)과 [Windows App Runtime 1.8](https://learn.microsoft.com/windows/apps/windows-app-sdk/downloads-archive#windows-app-sdk-18)의 x64 버전을 먼저 설치하세요. Windows App Runtime 1.8.12 이상(1.8 계열)이 필요합니다.
- 1.0.0.17을 사용 중이라면 Viewfy를 닫고 기존 경로에 설치하세요. 설치 프로그램은 이전 배포본과 해시가 같은 런타임 파일만 정리합니다. 설정과 수정한 파일은 유지합니다.
- 앱을 지워도 다른 프로그램이 사용하는 공용 런타임은 유지됩니다.

## 사용법

- **마우스 드래그** — 기본값은 ‘이미지 또는 창 이동’입니다. 사진이 창에 들어오면 창을, 확대해서 넘치면 사진을 움직입니다. 보기 → 옵션 → 조작 → 왼쪽 클릭에서 변경할 수 있습니다.

- **이미지 정보** — Tab으로 파일 이름, 폴더 내 순서, 크기, 수정 시각, 해상도와 형식을 표시하거나 숨깁니다. 보기 → 옵션 → 조작 → 파일 | 속성에서 단축키를 변경할 수 있습니다. 파일 메뉴의 속성은 Windows 파일 속성 창을 엽니다.
- **탐색기 정렬** — 이동 → 정렬 → 탐색기 설정 (역순)을 선택하면 탐색기에 보이는 이미지 순서를 거꾸로 따라갑니다.
- **이미지 열기** — 파일이나 폴더를 빈 창에 끌어다 놓거나 파일 메뉴에서 엽니다.
- **창 크기** — 보기 → 창 크기 → 자동 맞춤(`Alt+4`)으로 큰 사진을 화면에 맞춥니다. 다음 실행 때는 마지막 일반 창의 위치와 크기를 복원합니다.
- **전체 화면** — 이미지를 더블클릭합니다. 전체 화면에서 이미지를 드래그하거나 `Esc`를 누르면 원래 창으로 돌아갑니다.
- **탐색기 미리보기** — 설치할 때 탐색기 메뉴 추가를 선택하거나 보기 메뉴에서 켭니다. 보기 → 옵션 → 보기에서 ‘컨텍스트 메뉴에 미리보기 표시’를 해제하면 열기 명령만 남습니다. Windows 11에서는 우클릭 후 ‘더 많은 옵션 표시’에서 찾을 수 있습니다.

## 빌드

.NET 10 SDK, Visual Studio C++ x64(v145), Windows SDK 환경에서 PowerShell로 ./build.ps1 실행.
SDK를 별도로 풀어둔 경우 ./build.ps1 -SdkRoot <10.0.26100.0의 Include, Lib, bin이 있는 경로> 사용.
실행 파일은 bin/Release/net10.0-windows10.0.26100.0/win-x64/Viewfy.exe 입니다.

### 설치 파일 만들기

위 빌드를 완료한 뒤 Inno Setup 6(한국어 언어 파일 포함)으로 빌드합니다.

```powershell
dotnet publish Viewfy.csproj -c Release -r win-x64 --self-contained false -o publish
ISCC.exe setup.iss
```

설치 대상은 `setup.iss`의 파일 목록으로 제한합니다. 패키지를 변경하면 WinUI와 셸 확장의 DLL 참조 및 런타임 최소 버전, Microsoft 설치 파일 주소와 SHA-256을 함께 확인하세요. `runtime-17.sha256`은 기존 1.0.0.17에 포함됐던 런타임 파일만 식별하는 업그레이드용 목록입니다.

## 출처

voidtools/voidImageViewer의 로컬 수정본을 native에 보존했습니다. native/LICENSE와 native/libwebp/COPYING 및 PATENTS를 참조하세요. 신규 코드는 루트 LICENSE를 따릅니다. 개인 설정 Viewfy.ini는 Git에서 제외합니다.
