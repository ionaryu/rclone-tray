# RcloneTray

[English](README.md) | 한국어

[![최신 릴리스](https://img.shields.io/github/v/release/ionaryu/rclone-tray?display_name=tag)](https://github.com/ionaryu/rclone-tray/releases/latest)
[![플랫폼](https://img.shields.io/badge/Windows-10%2F11%20x64-0078D4)](#요구-환경)
[![.NET](https://img.shields.io/badge/.NET-10-512BD4)](#요구-환경)

RcloneTray는 `rclone mount gcrypt: X:` 마운트를 Windows 알림 영역에서 시작·감시·종료하는
작은 WinForms 프로그램입니다. .NET 10의 `ApplicationContext`와 `NotifyIcon`만 사용하며
Electron, WebView2, Tauri 같은 추가 런타임이나 NuGet 패키지는 쓰지 않습니다.

마운트가 정상인지, rclone이 파일을 업로드 중인지·대기 중인지, 이번 업로드 묶음이 몇 %까지
왔는지를 트레이 아이콘과 마우스 설명, 상세 창에서 보여 줍니다. 트레이 메뉴·마우스 설명·
상태 창·알림·대화 상자·진단 로그 문장은 처음 실행할 때 Windows 표시 언어를 따릅니다.
한국어 Windows에서는 한국어, 그 밖의 표시 언어에서는 English로 시작하며, 트레이 메뉴의
**언어**에서 언제든 영어와 한국어 사이를 바꿀 수 있습니다. 설치 마법사에서는 English와
한국어를 고를 수 있습니다.

## 주요 기능

- **마운트 감시:** 앱 시작 약 0.75초 뒤 rclone을 시작하고, 3초마다 VFS 상태와 드라이브
  접근 여부를 확인합니다. rclone이 비정상 종료하면 제한된 백오프로 다시 시작합니다.
- **트레이에서 바로 보이는 동기화 상태:** 상태별 색·아이콘과 마우스 설명(툴팁)에 유휴,
  업로드 대기, 동기화 중과 전체 진행률을 표시합니다.
- **전체 상태 창:** 트레이 아이콘을 두 번 클릭하면 진행 막대·퍼센트, 완료/전체 바이트,
  속도, 남은 시간, 활성 업로드 파일별 행, 마운트 정보, VFS 캐시 사용량, 오류를 실시간으로
  보여 주는 창이 열립니다. 제목 옆과 트레이 메뉴 상단에 현재 앱 버전을 표시합니다.
- **English·한국어 UI:** 메뉴·툴팁·상태·대화 상자·알림·로그 문장을 모두 번역했습니다.
  트레이 메뉴의 **언어**에서 영어와 한국어를 바로 바꿀 수 있고, 고른 언어는 저장됩니다.
  처음 실행할 때는 Windows 표시 언어를 따르며, `RCLONETRAY_LANG=en` 또는 `ko`로 그 시작
  언어를 바꿀 수 있습니다.
- **가볍고 권한 부담 없음:** 설치 프로그램은 2.20MB이며 관리자 권한 없이 현재 사용자용으로
  설치됩니다. 기본 설치 위치는 `%LOCALAPPDATA%\Programs\RcloneTray`이고, 설치된 .NET 10
  Desktop 런타임을 사용합니다.
- **안전한 수명 주기:** rclone을 `KILL_ON_JOB_CLOSE`가 설정된 Windows 작업 개체에 넣어
  트레이 앱이 비정상 종료해도 자식 프로세스가 함께 끝납니다. 정상 종료는 rclone RC의
  `core/quit`을 사용합니다.

## 요구 환경

- Windows 10/11 x64
- 미리 빌드한 앱 실행: [.NET 10 Desktop 런타임](https://dotnet.microsoft.com/download/dotnet/10.0)
  (소스 빌드에는 .NET 10 SDK와 Windows Desktop 대상 팩)
- `rclone`(WinGet 패키지 권장)과 [WinFsp](https://winfsp.dev/)
- `%APPDATA%\rclone\rclone.conf`에 구성된 `gcrypt:` 리모트(예: `gdrive:`를 감싼 crypt)
- 쓸 수 있는 캐시 폴더와 비어 있는 마운트 드라이브 문자(기본값 `X:`)
- 설치 프로그램을 다시 빌드할 때만 [Inno Setup](https://jrsoftware.org/isinfo.php) 6.7 이상

기본 캐시 폴더는 `%LOCALAPPDATA%\RcloneTray\cache`입니다. 설치 마법사에서 캐시 폴더와
마운트 드라이브 문자를 입력하며, 나중에 트레이 **옵션...**에서도 바꿀 수 있습니다. 나머지
기본값은 [설정](#설정)을 참고하세요.

## 설치

최신판은 [GitHub Releases](https://github.com/ionaryu/rclone-tray/releases/latest)에서
받을 수 있습니다.

**v1.3.0** 파일:

| 파일 | 주소 |
|---|---|
| 설치 프로그램 (2.20MB) | [RcloneTray-Setup-1.3.0-win-x64.exe](https://github.com/ionaryu/rclone-tray/releases/download/v1.3.0/RcloneTray-Setup-1.3.0-win-x64.exe) |
| SHA-256 체크섬 | [RcloneTray-Setup-1.3.0-win-x64.exe.sha256](https://github.com/ionaryu/rclone-tray/releases/download/v1.3.0/RcloneTray-Setup-1.3.0-win-x64.exe.sha256) |

```text
830e8bdc09dcc47d0159c68ea4af2220d0dd2fec92c1a4532e4fd23c48f14ba7
```

- 이 설치 프로그램은 **프레임워크 종속** 방식입니다. 앱 파일 4개(약 0.4MB)만 담고 .NET
  런타임 DLL은 넣지 않으므로, .NET 10 Desktop 런타임이 설치돼 있어야 합니다.
  런타임까지 포함한 이식용 설치본은 소스에서 `-SelfContained`로 만들 수 있습니다.
- 관리자 권한 없이 현재 사용자용으로 `%LOCALAPPDATA%\Programs\RcloneTray`에 설치됩니다
  (`{userpf}\RcloneTray`). 설치 마법사에서 설치 경로를 바꿀 수 있고, rclone 캐시 폴더
  (기본값 `%LOCALAPPDATA%\RcloneTray\cache`)와 마운트 드라이브 문자(기본값 `X:`)도
  입력합니다. 시작 메뉴 바로 가기, 선택적 바탕 화면 바로 가기, 제거 항목을 만들고, 제거할
  때 이 앱이 등록한 `HKCU\...\Run` 값도 지웁니다. 캐시와 로그 파일은 남깁니다.
- 로그는 기본적으로 꺼져 있습니다. 트레이 **옵션...**에서 **로그 파일 쓰기**를 켜면
  rclone 로그와 트레이 진단 로그를 `%LOCALAPPDATA%\RcloneTray\logs`에 기록합니다.
- 설치 마법사 첫 화면에서 **English** 또는 **한국어**를 고릅니다. 고른 언어가 마법사
  문구, 작업·실행 설명, 설치 전 안내(`BEFORE-INSTALL-en.txt` 또는 `BEFORE-INSTALL.txt`)에
  적용됩니다. 앱 자체의 언어는 처음 실행할 때 Windows 표시 언어를 따르며, 이후 트레이
  메뉴에서 바꿀 수 있습니다. 설치 언어와는 별개입니다.
- 설치가 끝나도 앱을 자동으로 실행하지 않습니다. 마지막 화면에서 **RcloneTray 실행**을
  체크하면 설치 관리자가 자식 프로세스로 앱을 시작합니다. 이 경우에도 RcloneTray는
  WinGet의 `Links\rclone.exe` 기호 링크 대신 실제 패키지 실행 파일을 사용합니다.
- 설치 프로그램은 **코드 서명이 없습니다.** Windows SmartScreen이 “알 수 없는 게시자”
  경고를 보여 줄 수 있으니, 위 SHA-256을 확인한 뒤 **추가 정보 → 실행**을 선택하세요.
- 기존 RcloneTray가 실행 중이면 같은 폴더에 덮어쓰기 전에 트레이 메뉴에서 **종료**하세요.
  설치 프로그램은 단일 인스턴스 뮤텍스로 실행 중인 마운트를 보호합니다.

## 처음 전환할 때

RcloneTray는 **자기가 시작한 rclone 프로세스만** 제어합니다. 진행 중인 업로드를 마친 뒤
기존 예약 작업 마운트를 정리하세요.

1. rclone 리모트를 마운트하던 이전 예약 작업을 중지하거나 삭제하고, 그 작업이 시작한
   rclone 프로세스를 종료합니다.
2. 이전 마운트가 RcloneTray에서 선택한 드라이브 문자(`X:` 기본값)를 아직 점유하고
   있다면, 업로드가 끝난 뒤에만 그 마운트를 해제하거나 로그아웃·로그인으로 정리합니다.

3. 설치 파일을 일반 탐색기에서 실행합니다. **관리자 권한으로 실행하면 안 됩니다.**
4. 시작 메뉴에서 **RcloneTray**를 실행하면 약 0.75초 뒤 `rclone mount gcrypt: X:`를
   시작합니다.
5. 로그인 때마다 자동 실행하려면 트레이 아이콘을 오른쪽 클릭해 **Windows 시작 시 자동
   실행**을 한 번 선택합니다. `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`에
   `RcloneTray` 값이 등록됩니다. 앱을 관리자 권한으로 실행하면 `--network-mode` 드라이브가
   일반 권한 탐색기에 보이지 않으므로, RcloneTray와 Visual Studio 모두 관리자 권한 없이
   실행하세요.

전환 후에는 모든 rclone 프로세스를 멈추거나 이전 예약 작업을 다시 켜는 스크립트를
사용하지 마세요.

## 트레이 표시와 메뉴

![상태별 트레이 아이콘: 유휴, 동기화 중, 대기, 확인 필요, 재시도, 중지](docs/images/tray-icons-ko.png)

| 트레이 아이콘 | 뜻 |
|---|---|
| 초록 원·체크 | 마운트됨, 업로드 대기·진행 없음 |
| 파란 원·위쪽 화살표·진행 링 | 동기화 중(업로드 중), 링은 현재 묶음의 진행률 |
| 파란 원·시계 | 업로드 대기 중 (예: rclone `vfs-write-back` 지연 시간) |
| 주황 원·느낌표 | 마운트 확인 필요(성능 저하 또는 확인 중) |
| 빨강 원·X | 마운트 사용 불가, 자동 재시도 예약됨 |
| 회색 원·정사각형 | 중지됨 |
| 주황 점 세 개 | 시작 또는 중지 중 |

**마우스 올리기.** 트레이 설명에 `RcloneTray · 동기화 중 42% · 2.5 MiB/s`,
`RcloneTray · 동기화 대기 0% · 3개`, `RcloneTray · 마운트됨 · 업로드 없음`처럼 표시됩니다.
Windows 알림 아이콘 설명의 63자 제한 안에서 핵심만 보여 줍니다.

**두 번 클릭 / 상태 보기.** 실시간 **RcloneTray 상태** 창이 열립니다.

- 큰 동기화 상태, 퍼센트, 진행 막대
- 완료/전체 바이트, 합산 속도, 예상 남은 시간
- 업로드 중·대기 중 파일 수, 동기화 묶음 시작 시각, 최근 완료 시각
- 활성 업로드 파일마다 이름, 파일별 퍼센트, 전송량, 속도
- 마운트 상태, rclone PID, 마운트 시각, RC 주소, 다음 재시도
- VFS 캐시 사용량·파일 수·오류 여부와 캐시·로그 경로
- 드라이브 열기, 캐시 폴더 열기, 로그 보기 버튼

창은 감시 주기와 같이 3초마다 갱신됩니다. 창을 닫아도 트레이 앱은 계속 실행됩니다.

**오른쪽 클릭 메뉴.**

- 첫 줄에는 `상태: 마운트됨 · 동기화 중 42%`처럼 요약이 나옵니다.
- **마운트 시작 / 마운트 중지 / 다시 시작** — 수동 제어입니다. 중지는 예약된 자동 재시도를
  멈춥니다.
- **상태 보기** — 위의 실시간 상태 창을 엽니다.
- **X: 드라이브 열기 / 캐시 폴더 열기** — 기본 탐색기로 엽니다.
- **로그 보기** — rclone 로그와 트레이 로그를 기본 편집기로 엽니다.
- **Windows 시작 시 자동 실행** — 현재 사용자의 `HKCU` Run 값을 켜거나 끕니다.
- **종료** — `core/quit`으로 rclone을 종료한 뒤 트레이 앱을 닫습니다.

영문 UI에서는 **Start mount**, **Stop mount**, **Restart**, **Show status**,
**Open X: drive**, **Open cache folder**, **View logs**, **Run at Windows startup**,
**Exit**로 표시됩니다.

아이콘을 두 번 클릭하면 이제 드라이브가 아니라 상태 창이 열립니다. 드라이브는 오른쪽
클릭 메뉴나 상태 창의 **드라이브 열기** 버튼으로 엽니다.

## 동기화 진행률 계산 방식

3초마다 rclone의 읽기 전용 RC API 세 개와 로컬 파일 시스템 확인 한 가지를 사용합니다.

- `vfs/stats` 응답과 `X:\` 루트 접근 가능 여부로 마운트 생존을 판정합니다.
- `vfs/queue`는 현재 업로드 묶음을 보여 줍니다. 각 항목에는 안정적인 ID, 크기, `uploading`
  상태가 있고 `vfs-write-back` 때문에 업로드 전 대기 중인 파일도 포함됩니다.
- `core/stats`는 실제 전송 중인 파일의 현재 바이트, 속도, 오류 누적값을 제공합니다.

진행률은 프로세스 전체의 누적 전송량이 아니라 **현재 업로드 묶음**을 기준으로 계산합니다.

```text
퍼센트 = floor(100 × (이번 묶음에서 완료된 파일 크기 + 전송 중인 파일의 현재 바이트)
               ÷ (이번 묶음에 들어온 모든 파일 크기))
```

- `vfs/queue`에 업로드 중으로 있다가 사라진 파일은 완료된 것으로 계산합니다. 아직 대기
  중일 때 취소·삭제돼 사라진 파일은 완료로 세지 않고 묶음 전체 크기에서 뺍니다.
- 큐가 완전히 비기 전에 새로 더티 상태가 된 파일이 들어오면 같은 묶음의 전체 크기에
  추가됩니다.
- 실패한 업로드를 재시도하면 그 파일의 부분 전송 바이트가 0부터 다시 시작하므로 퍼센트가
  내려갈 수 있습니다. 큐 항목이 남아 있는 동안에는 최대 99%로 표시하고, 큐가 비면
  “업로드 없음”과 마지막 완료 시각으로 바뀝니다.
- 속도는 현재 업로드 중인 파일의 최근 평균 속도(`speedAvg`, 0이면 `speed`)를 합산한
  값입니다. 남은 시간은 남은 묶음 바이트를 이 합산 속도로 나눈 예상치라서 전송 중에
  흔들릴 수 있습니다.
- `vfs/queue`를 읽지 못하면 퍼센트 없이 개수만 표시하는 방식으로 물러섭니다. `core/stats`를
  읽지 못하면 마지막으로 본 파일별 바이트를 유지하되 속도·남은 시간은 표시하지 않습니다.
  두 경우 모두 정상 마운트를 실패로 처리하지 않습니다.

이 표시는 이 마운트된 드라이브가 rclone VFS에 기록한 파일의 업로드 큐를 위한 것이며,
`rclone sync` 작업 전반을 보여 주는 대시보드는 아닙니다. 트레이 앱은 사용자 파일을 읽거나
쓰지 않고 동기화 작업을 시작하지도 않습니다. 실제 업로드는 `X:`에 파일을 쓴 결과로 rclone
VFS가 수행합니다.

## 설정

기본 마운트 명령은 다음과 같습니다.

```text
mount gcrypt: X:
  --rc --rc-no-auth --rc-addr 127.0.0.1:5572
  --cache-dir "%LOCALAPPDATA%\RcloneTray\cache"
  --vfs-cache-mode full
  --vfs-cache-max-size 10G
  --vfs-cache-max-age 5m
  --dir-cache-time 12h
  --network-mode
  --links
  --config "%APPDATA%\rclone\rclone.conf"
```

트레이 **옵션...**에서 마운트 드라이브 문자, 캐시 폴더, 로그 파일 쓰기를 바꿀 수 있습니다.
값은 `HKCU\Software\RcloneTray`에 사용자별로 저장되며 바로 적용됩니다. 마운트가 실행 중일
때는 새 설정으로 다시 시작합니다. 리모트, RC 주소, 캐시 한도, 로그 수준을 바꾸려면
[`src/RcloneTray/TrayOptions.cs`](src/RcloneTray/TrayOptions.cs)의 초기값을 고친 뒤 다시
빌드하세요. 리모트는 `gcrypt:`처럼 콜론으로 끝나야 하고, 마운트 지점은 `X:` 형식의 드라이브
문자여야 합니다. 캐시 폴더는 `C:`를 포함한 아무 로컬 드라이브에나 둘 수 있습니다. 로그를
켜면 rclone에도 `--log-file`과 `--log-level`을 넘기고, 끄면 둘 다 넘기지 않습니다.

| 항목 | 기본값 |
|---|---|
| 리모트 / 마운트 지점 | `gcrypt:` → `X:` (마운트 지점은 옵션에서 변경) |
| rclone VFS 캐시 | `%LOCALAPPDATA%\RcloneTray\cache` |
| rclone 임시 폴더 (`TEMP` / `TMP`) | `<캐시 폴더>\temp` |
| rclone 로그 (로그를 켰을 때만) | `%LOCALAPPDATA%\RcloneTray\logs\rclone-mount.log` |
| 트레이 진단 로그 (로그를 켰을 때만) | `%LOCALAPPDATA%\RcloneTray\logs\rclone-tray.log` |
| rclone 자식 작업 폴더 | 캐시 폴더의 상위 폴더 |
| rclone 설정 파일(읽기만 함) | `%APPDATA%\rclone\rclone.conf` |

로그는 기본적으로 꺼져 있고 로그 파일을 만들지 않습니다. 켰을 때 트레이 로그는 2MiB를
넘으면 다음 시작 때 `.old`로 한 번 돌립니다. 경로나 설정 파일이 없어도 앱이 죽지 않고
오류 상태로 남아 2·5·15·30·60초 간격으로 다시 시도합니다.

### UI 언어

앱을 처음 실행할 때는 `GetUserDefaultUILanguage`로 현재 사용자의 Windows 표시 언어를
읽습니다. 한국어 표시 언어면 한국어, 다른 표시 언어면 English를 씁니다. 트레이 메뉴의
**언어**에서 영어나 한국어를 고르면 메뉴·마우스 설명·상태 창·알림·오류 메시지와 새로
기록되는 진단 로그 문장이 다시 시작하지 않아도 바로 바뀝니다. 이미 열려 있는 상태 창도
새 언어로 다시 만들어집니다. 고른 언어는 `HKCU\Software\RcloneTray`의 `Language` 값에
저장되어 다음 실행에도 유지됩니다.

실행 전에 환경 변수 `RCLONETRAY_LANG=ko` 또는 `RCLONETRAY_LANG=en`을 지정하면 저장된
선택과 Windows 표시 언어보다 우선해 그 실행의 시작 언어를 정합니다. 설치 마법사의 언어
선택은 설치 화면에만 적용되며 설치된 앱 언어와는 별개입니다.

선택한 언어는 트레이 메뉴, 마우스 설명, 상태 창, 알림, 오류 메시지, 진단 로그 문장까지
앱이 보여 주는 모든 문구에 적용됩니다. 예를 들어 실제 rclone 실행 파일 경로는 한국어
UI에서 `rclone 실행 파일:`로, 영문 UI에서 `rclone executable:`로 기록됩니다.

### rclone 실행 파일 찾기

RcloneTray는 앱 옆, `PATH`, 현재 사용자의 WinGet Links 폴더 순서로 `rclone.exe`를
찾습니다. `%LOCALAPPDATA%\Microsoft\WinGet\Links\rclone.exe` 같은 기호 링크는 실행 전에
실제 대상인 `WinGet\Packages\Rclone.Rclone_...\rclone.exe` 경로로 바꿉니다. 설치 마법사가
띄운 자식 프로세스에서 WinGet 링크를 직접 시작하면 Win32 오류 448(“신뢰할 수 없는 탑재
지점”)이 날 수 있기 때문입니다. 그 문맥에서 링크 해석까지 막히면 WinGet 패키지 폴더에서
`rclone.exe`를 직접 찾습니다. 실제로 실행한 경로는 트레이 로그의 `rclone 실행 파일:`
(영문 UI에서는 `rclone executable:`) 줄에 남습니다.

## 수명 주기와 복구

- **시작:** 앱을 띄운 뒤 약 0.75초 후 rclone을 실행합니다. 명령줄에서 시작한 마운트는
  `mount/listmounts`에 나오지 않으므로, 설정한 VFS에 대한 `vfs/stats` 응답과 드라이브 루트
  접근 여부로 준비됐는지 확인합니다.
- **감시:** 3초마다 확인합니다. VFS 응답이 없거나 드라이브에 접근할 수 없으면 주황 상태로
  표시하고, 실패가 반복되면 다시 시작합니다. 다음 확인에서 정상으로 돌아오면 알림 없이
  표시만 조용히 정상으로 바꿉니다. 이 앱이 소유한 CLI 마운트에는
  `mount/unmount`가 “mount not found”를 돌려주므로 정리에는 `core/quit`을 쓰고, 5초 안에
  끝나지 않으면 작업 개체를 종료합니다.
- **비정상 종료:** rclone이 예기치 않게 끝나면 종료 코드를 기록하고 2 → 5 → 15 → 30 → 60초
  간격으로 다시 시작합니다. 2분 동안 안정되면 간격을 초기화합니다. **마운트 중지**를
  선택하면 직접 다시 시작할 때까지 자동 재시도를 멈춥니다.
- **충돌 보호:** rclone은 `KILL_ON_JOB_CLOSE` 작업 개체에 들어갑니다. RcloneTray가 충돌하거나
  작업 관리자에서 끝나도 Windows가 rclone과 그 자식 프로세스를 함께 종료하고 드라이브를
  해제합니다.
- **정상 종료:** `core/quit`으로 rclone에 종료를 요청해 드라이브를 해제합니다. 5초 안에
  종료되지 않으면 작업 개체를 종료합니다.

## RC API와 보안 범위

rclone을 `--rc-no-auth`와 `127.0.0.1:5572`로 실행합니다. 앱은 루프백이 아닌 RC 주소와
포트를 거부하지만, 인증 없는 로컬 RC는 같은 PC에서 같은 사용자로 실행되는 다른 프로그램이
호출할 수 있습니다. 포트 포워딩, 프록시, 방화벽 규칙으로 이 포트를 외부에 노출하지 마세요.
이 로컬 신뢰 모델이 맞지 않으면 `--rc-no-auth`를 빼고 rclone RC 인증을 클라이언트에
추가해야 합니다. 앱은 감시용 `vfs/stats`, `vfs/queue`, `core/stats`와 종료용 `core/quit`만
호출하며, CLI 마운트에서 동작하지 않는 `mount/listmounts`·`mount/unmount`는 쓰지 않습니다.

## 소스 빌드

준비물은 .NET 10 SDK와 Windows Desktop 대상 팩, 설치본을 만들 때만 Inno Setup 6.7 이상입니다.

1. `RcloneTray.sln`을 Visual Studio에서 열고 **Release**를 빌드합니다. 실행할 때는 관리자
   권한이 아닌 Visual Studio 또는 실행 파일을 사용하세요.
2. PowerShell에서 경량 설치본을 빌드하려면:

   ```powershell
   pwsh -ExecutionPolicy Bypass -File .\scripts\build-installer.ps1
   ```

   프레임워크 종속 win-x64 앱을 `artifacts\publish\win-x64`에 게시하고 Inno Setup을 실행해
   `dist\` 아래에 설치본과 `.sha256`을 생성합니다.
3. .NET 10 Desktop 런타임까지 포함한 이식용 설치본이 필요하다면:

   ```powershell
   pwsh -ExecutionPolicy Bypass -File .\scripts\build-installer.ps1 -SelfContained
   ```

   출력 이름은 `dist\RcloneTray-Setup-1.3.0-win-x64-self-contained.exe`이며 크기는 35MB
   안팎입니다. GitHub 릴리스에는 프레임워크 종속 설치본만 첨부합니다.

NuGet 패키지는 사용하지 않습니다. 대상 프레임워크는 `net10.0-windows`입니다. 내장
`app.manifest`는 `asInvoker`를 요청하고 올바른 `urn:schemas-microsoft-com:asm.v2`
`trustInfo` 네임스페이스를 선언합니다. 릴리스 점검에서 `mt.exe -validate_manifest`를
통과했습니다.

## 릴리스 검증 범위

이 릴리스는 Windows 11 x64와 rclone v1.76.1에서 확인했습니다.

- Windows 표시 언어가 한국어로 감지됐습니다. 문자열 목록 검사에서 두 언어의 문자열 속성
  158개와 서식 메서드 76개를 모두 확인했고, English 출력에는 한글이 없습니다.
- 상태 창과 트레이 메뉴에 `v1.3.0`이 표시됐습니다. 가짜 rclone과 로컬 제어 서버로
  `Starting → Mounted → Degraded → Mounted` 전환에서 복구 알림이 추가로 뜨지 않는 것을
  확인했고, `Degraded`·`Mounted` 상태 문구가 English와 한국어로 즉시 갱신되는지도
  확인했습니다.
- 시험용 트레이 문맥에서 **언어**를 English로 바꾸자 메뉴·툴팁·상태 문구와 열린 상태 창이
  English로 다시 만들어졌고, 한국어로 되돌리자 즉시 한국어로 돌아왔습니다. 고른 값은
  `HKCU\Software\RcloneTray\Language`에 저장되어 다음 초기화에서도 유지됐습니다.
- 게시한 실행 파일에서 추출한 내장 매니페스트가 XML로 읽히고
  `mt.exe -validate_manifest`를 통과했습니다.
- v1.3.0 설치본을 조용히 실행해 기본 사용자별 설치 폴더에 네 파일을 설치했고, 게시본과 해시가
모두 같았습니다. 제거 항목은 `RcloneTray 1.3.0`, 자동 실행 등록은 기존 경로를
  유지했습니다. 설치 뒤 트레이 앱을 실행해 `X:` 마운트와 `vfs/stats` 응답을 확인했습니다.

v1.2.0에서 확인한 격리된 English/한국어 설치·제거와 **사용자 클라우드가 아닌 로컬 테스트
리모트**의 업로드 진행률 시험은 이번 릴리스에서 다시 실행하지 않았습니다. 확인하지 않은
범위: 임의의 제3자 rclone 리모트, x64가 아닌 Windows, Windows 10 환경, 한국어가 아닌
Windows에서의 실제 설치(English는 이 한국어 Windows에서 `RCLONETRAY_LANG=en`, 시험용
트레이 문맥의 언어 전환과 언어 ID 단위 검사로 확인), 인증을 켠 RC, rclone이 다르게 보고하는
멀티파트 서버 측 복사 작업의 업로드 진행률. 진행률은 공개 rclone RC 필드를 사용하므로,
화면이 예상과 다르면 사용 중인 rclone 버전의 `vfs/queue`·`core/stats` 응답을 확인하세요.

## 프로젝트 구성

```text
RcloneTray.sln
src/RcloneTray/
  Program.cs                    진입점, 관리자 권한 거부, 단일 인스턴스 뮤텍스
  TrayApplicationContext.cs     트레이 아이콘·툴팁·메뉴, 알림, 상태 창 수명 주기
  StatusForm.cs                 두 번 클릭으로 여는 실시간 전체 상태 창
  StatusPresentation.cs         바이트·속도·남은 시간 문구와 툴팁
  TrayIconRenderer.cs           상태·진행률별 트레이 아이콘 그리기
  SyncProgressTracker.cs        업로드 묶음별 진행률·속도·남은 시간 추적
  ServiceStatus.cs              마운트·동기화·VFS 상태 레코드
  RcloneMountService.cs         시작·중지·재시작, 상태 감시, 동기화 통계, 백오프
  RcloneRcClient.cs             로컬 RC HTTP 클라이언트
  RcloneRcModels.cs             RC 요청·응답 모델과 JSON 소스 생성 컨텍스트
  RcloneCommandBuilder.cs       rclone 인자 구성
  RcloneLocator.cs              rclone.exe 찾기·WinGet 링크 해석과 패키지 폴백
  StartupRegistration.cs        HKCU Run 등록
  NativeMethods.cs              작업 개체·아이콘 P/Invoke
  SafeJobHandle.cs              작업 개체 핸들 정리
  TrayOptions.cs                기본값과 설정 검증
  AppSettings.cs                사용자별 레지스트리 설정
  OptionsForm.cs                옵션 대화 상자
  TrayLog.cs                    옵션으로 켜는 진단 로그
  AppVersion.cs                 실행 파일 버전 문자열
  Ui.cs                         UI 언어 선택·저장과 직접 지정
  UiStrings.cs                  두 언어 문자열 계약
  EnglishUiStrings.cs           English 메뉴·툴팁·상태·알림·로그 문구
  KoreanUiStrings.cs            한국어 메뉴·툴팁·상태·알림·로그 문구
  app.manifest                  asInvoker + 호환성 매니페스트
  Assets/RcloneTray.ico         앱·설치 프로그램 아이콘
installer/
  RcloneTray.iss                Inno Setup 스크립트
  BEFORE-INSTALL.txt            한국어 설치 전 확인 사항
  BEFORE-INSTALL-en.txt         English 설치 전 확인 사항
scripts/
  build-installer.ps1           릴리스 게시(기본 프레임워크 종속)·Inno Setup 컴파일·SHA-256
  generate-icon.py              아이콘 생성 스크립트
docs/images/                    트레이 아이콘 미리 보기
```

## 라이선스

[![License: MITNC-1.0](https://img.shields.io/badge/License-MITNC--1.0-red.svg)](https://github.com/the-shop/mitnc/blob/v1.0/LICENSE)

이 프로젝트는 **MIT + NO CLAUDE License (MITNC-1.0)** 로 배포합니다. 전문은 [LICENSE](LICENSE)에 있습니다.

MITNC-1.0은 MIT식 사용·수정·재배포·판매 권한을 모두에게 주되, Anthropic, PBC와 그 계열사·대리인·크롤러·학습·평가 파이프라인 등(Excluded Party)에게는 이 작업물에 대한 어떤 권리도 허용하지 않는 소스 공개(source-available) 라이선스입니다. OSI 오픈 소스 인증 라이선스는 아닙니다.
