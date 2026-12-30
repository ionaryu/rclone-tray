# RcloneTray

English | [한국어](README.ko.md)

[![Latest release](https://img.shields.io/github/v/release/ionaryu/rclone-tray?display_name=tag)](https://github.com/ionaryu/rclone-tray/releases/latest)
[![Platform](https://img.shields.io/badge/Windows-10%2F11%20x64-0078D4)](#requirements)
[![.NET](https://img.shields.io/badge/.NET-10-512BD4)](#requirements)

RcloneTray is a small Windows notification-area app that starts, watches and stops an
`rclone mount gcrypt: X:` mount. It is built on .NET 10 WinForms with only
`ApplicationContext` and `NotifyIcon` — no Electron, WebView2 or Tauri, and no NuGet
packages.

It shows whether a mount is healthy, whether rclone is uploading or queued, and how far
the current upload batch has progressed. The tray menu, hover text, status window,
notifications, dialogs and diagnostic log sentences start in the Windows display language:
Korean on Korean Windows, English otherwise, and can be switched between English and
Korean from the tray **Language** submenu at any time. The installer lets you choose
English or 한국어.

## Highlights

- **Mount supervision:** starts rclone about 0.75 seconds after the app, checks the VFS
  and the mounted drive every 3 seconds, and recovers from crashes with bounded backoff.
- **Live sync state in the tray:** a colour/glyph icon and its hover text show whether the
  drive is idle, waiting to upload, or uploading, including the overall percentage.
- **Full status window:** double-click the tray icon to open a live form with a progress
  bar, transferred/total bytes, speed, ETA, active upload rows, mount details, VFS cache
  usage and error indicators. The current app version appears next to its title and
  near the top of the tray menu.
- **English and Korean interface:** every menu item, tooltip, status label, dialog,
  notification and log sentence is localized. The **Language** tray submenu switches
  between English and Korean immediately and saves the choice. The first launch follows
  the Windows display language; `RCLONETRAY_LANG=en` or `ko` overrides that startup choice.
- **Small and per-user:** the installer is 2.20 MB and needs no administrator rights. It
  installs into `%LOCALAPPDATA%\Programs\RcloneTray` by default and reuses the installed
  .NET 10 Desktop Runtime.
- **Safe lifecycle:** rclone runs in a Windows Job Object with `KILL_ON_JOB_CLOSE`, so the
  child process ends if the tray app exits unexpectedly. Graceful exit uses rclone's
  `core/quit`.

## Requirements

- Windows 10 or 11, x64
- [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0) to run the
  prebuilt app (.NET 10 SDK and Windows Desktop targeting pack to build it)
- `rclone` (the WinGet package is recommended) and [WinFsp](https://winfsp.dev/)
- An rclone config at `%APPDATA%\rclone\rclone.conf` with a `gcrypt:` remote (for example
  a `gdrive:` → crypt chain)
- A writable cache folder and an unused drive letter for the mount (`X:` by default)
- [Inno Setup](https://jrsoftware.org/isinfo.php) 6.7 or newer only for rebuilding the
  installer

The default cache folder is `%LOCALAPPDATA%\RcloneTray\cache`. The installer asks for
the cache folder and mount drive letter; you can change them later from the tray
**Options...** dialog. See [Configuration](#configuration) for the remaining defaults.

## Installation

Download the latest release from
[GitHub Releases](https://github.com/ionaryu/rclone-tray/releases/latest).

For **v1.3.0**:

| Asset | Link |
|---|---|
| Installer (2.20 MB) | [RcloneTray-Setup-1.3.0-win-x64.exe](https://github.com/ionaryu/rclone-tray/releases/download/v1.3.0/RcloneTray-Setup-1.3.0-win-x64.exe) |
| SHA-256 checksum | [RcloneTray-Setup-1.3.0-win-x64.exe.sha256](https://github.com/ionaryu/rclone-tray/releases/download/v1.3.0/RcloneTray-Setup-1.3.0-win-x64.exe.sha256) |

```text
830e8bdc09dcc47d0159c68ea4af2220d0dd2fec92c1a4532e4fd23c48f14ba7
```

- The installer is **framework-dependent**: it packages four app files (about 0.4 MB) and
  does not bundle the .NET runtime DLLs. The .NET 10 Desktop Runtime must already be
  installed. A self-contained build is available from source with `-SelfContained`.
- It installs for the current user without elevation, at `%LOCALAPPDATA%\Programs\RcloneTray`
  by default (`{userpf}\RcloneTray`). The install path can be changed in the wizard, which
  also asks for the rclone cache folder (default
  `%LOCALAPPDATA%\RcloneTray\cache`) and the mount drive letter (default `X:`). It creates
  a Start menu shortcut, an optional desktop shortcut, an uninstall entry, and removes the
  app's `HKCU\...\Run` value on uninstall. Cache and log files are left in place.
- Logging is off by default. Enable **Write log files** in the tray **Options...** dialog
  to write the rclone log and tray diagnostics log under `%LOCALAPPDATA%\RcloneTray\logs`.
- The setup wizard first offers **English** or **한국어**. That choice changes the wizard
  text, task/run captions and the matching pre-install checklist
  (`BEFORE-INSTALL-en.txt` or `BEFORE-INSTALL.txt`). The app itself starts in the Windows
  display language and can then be switched from the tray menu, independently of the
  language chosen for setup.
- The installer does **not** start the app automatically. If you check **Launch
  RcloneTray** on the final wizard page, Windows starts the new process as a child of the
  installer; RcloneTray resolves rclone's real WinGet package executable for that case.
- The installer is **not code-signed**, so Windows SmartScreen may show an unknown
  publisher warning. Verify the SHA-256 above before choosing **More info → Run anyway**.
- If an older RcloneTray is running, exit it from the tray menu before installing or
  upgrading. Setup uses the app's single-instance mutex to avoid replacing a live mount.

## Before the first launch

RcloneTray manages **only the rclone process it starts itself**. Finish any pending upload
before switching, then retire any old scheduled-task mount:

1. Disable or delete the previous scheduled task that mounts the rclone remote, and stop
   its rclone process.
2. Make sure that previous mount is no longer holding the drive letter you select for
   RcloneTray (`X:` by default). Stop only that mount after its uploads have finished, or
   sign out and back in.

3. Run the installer from a normal Explorer window, **not** with **Run as administrator**.
4. Start **RcloneTray** from the Start menu. It starts `rclone mount gcrypt: X:` after about
   0.75 seconds.
5. To start it at sign-in, right-click the tray icon and choose **Run at Windows startup**.
   RcloneTray and Visual Studio must be run non-elevated so the
   `--network-mode` drive is visible to a normal Explorer.

RcloneTray refuses to run from an elevated token. After switching, do not use old mount
scripts that stop all rclone processes or re-enable the previous task.

## Tray indicator and menu

![Tray icon states: idle, syncing, waiting, degraded, retrying, stopped](docs/images/tray-icons-en.png)

| Tray icon | Meaning |
|---|---|
| Green circle with check | Mounted; no uploads queued or in progress |
| Blue circle with up arrow and progress ring | Syncing / uploading; the ring tracks current batch progress |
| Blue circle with clock | Upload waiting (for example, within rclone's `vfs-write-back` delay) |
| Orange circle with exclamation mark | Mount needs attention (degraded or being checked) |
| Red circle with X | Mount unavailable; an automatic retry is scheduled |
| Grey circle with square | Stopped |
| Amber dots | Starting or stopping |

**Mouse hover.** The tray tooltip shows the most useful live summary, for example
`RcloneTray · Syncing 42% · 2.5 MiB/s`, `RcloneTray · Waiting to sync 0% · 3` or
`RcloneTray · Mounted · No uploads`. The text stays within the 63-character Windows
notification-icon tooltip limit.

**Double-click / Show status.** Opens the live **RcloneTray Status** window. It contains:

- a large sync state, percentage and progress bar;
- completed/total bytes, aggregate speed and estimated remaining time;
- counts of actively uploading and waiting files, plus session start and last completion
  times;
- one row per active upload with its name, percentage, transferred bytes and current
  speed;
- mount state, rclone PID, mount time, RC address, next retry, VFS cache usage and cache
  errors, plus cache/log paths and buttons to open the drive, cache folder or logs.

The window refreshes with every monitor poll (every 3 seconds). Closing it does **not** exit
the tray app.

**Context menu.**

- The first line summarises state, e.g. `Status: Mounted · Syncing 42%`.
- **Start mount / Stop mount / Restart**. Stopping
  cancels scheduled retries.
- **Show status** opens the same live window.
- **Open X: drive / Open cache folder** opens the drive or VFS cache folder.
- **View logs** opens **Open rclone log** and **Open tray log** in the default editor.
- **Run at Windows startup** toggles the current user's `HKCU` Run entry.
- **Exit** exits rclone through `core/quit` and closes the app.

With the Korean interface these labels are **마운트 시작**, **마운트 중지**, **다시 시작**,
**상태 보기**, **X: 드라이브 열기**, **캐시 폴더 열기**, **로그 보기**, **Windows 시작 시
자동 실행** and **종료**.

Double-clicking the icon now opens the status window rather than the drive. Use the context
menu or the button in the status window to open the drive.

## How sync progress is calculated

The tray polls three lightweight, read-only rclone RC endpoints plus one local filesystem
check every 3 seconds:

- `vfs/stats` and a check that the `X:\` root is accessible determine mount health;
- `vfs/queue` lists the current upload batch: each item has a stable ID, size and an
  `uploading` flag, including queued items waiting for `vfs-write-back`;
- `core/stats` supplies the live per-file bytes, speed and error counters for active
  transfers.

Progress is calculated for the **current upload batch**, not as a lifetime counter:

```text
percent = floor(100 × (sizes of completed files in this batch + live bytes of active files)
                ÷ (sizes of all files in this batch))
```

- A file that disappears from `vfs/queue` while it was uploading counts as completed. A
  file cancelled or removed while still waiting is dropped from the batch instead of being
  counted as done.
- New dirty files that arrive before the queue fully drains enlarge the same batch.
- Retrying a failed upload resets that file's partial byte count, so the percentage can go
  down. It is capped at 99% while queue items remain; when the queue is empty the UI shows
  "no uploads" and the last completion time.
- Speed is the sum of the active uploads' recent average speed (`speedAvg`, falling back to
  `speed`). ETA is the remaining batch bytes divided by that aggregate speed, so it is an
  estimate and fluctuates during an upload.
- If `vfs/queue` is unavailable, the app falls back to count-only state without a
  percentage. If `core/stats` is unavailable, it keeps the last observed live byte counts
  without speed or ETA. Neither case marks a healthy mount as failed.

This is an upload-queue indicator for this mounted drive, not a general dashboard for
`rclone sync` jobs. The tray app never reads or writes user files and never starts a sync
job; rclone's VFS performs the writeback uploads caused by normal file writes to `X:`.

## Configuration

The default command is:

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

The tray **Options...** dialog changes the mount drive letter, the cache folder and whether
log files are written. The values are stored per user under `HKCU\Software\RcloneTray` and
apply immediately; the mount is restarted with the new settings if it was running. To change
the remote, RC address, cache limits or log level, edit the compiled defaults in
[`src/RcloneTray/TrayOptions.cs`](src/RcloneTray/TrayOptions.cs) and rebuild. The remote name
must end in `:` and the mount point must be a drive letter such as `X:`. The cache folder can
be on any local drive, including `C:`. When logging is enabled, rclone also receives
`--log-file` and `--log-level`; when it is off, neither option is passed.

| Item | Default |
|---|---|
| Remote / mount point | `gcrypt:` → `X:` (mount point is editable in Options) |
| rclone VFS cache | `%LOCALAPPDATA%\RcloneTray\cache` |
| rclone temp directory (`TEMP` / `TMP`) | `<cache folder>\temp` |
| rclone log (only when logging is enabled) | `%LOCALAPPDATA%\RcloneTray\logs\rclone-mount.log` |
| Tray diagnostics log (only when logging is enabled) | `%LOCALAPPDATA%\RcloneTray\logs\rclone-tray.log` |
| rclone child working directory | parent folder of the cache folder |
| rclone config (read-only) | `%APPDATA%\rclone\rclone.conf` |

Logging is off by default and creates no log files. When enabled, the tray log is rotated
once to `.old` on the next start when it exceeds 2 MiB. Missing paths or a missing config
do not crash the app: it stays in an error state and retries at 2, 5, 15, 30 and 60 second
backoff intervals.

### UI language

On its first launch RcloneTray reads the current user's Windows display language through
`GetUserDefaultUILanguage`. A Korean display language selects Korean; every other display
language selects English. Choosing English or Korean from the tray **Language** submenu
immediately updates the menu, hover text, status window, notifications, error messages
and newly written diagnostic log sentences without a restart. An open status window is
rebuilt in the new language too. The choice is stored in the `Language` value under
`HKCU\Software\RcloneTray` and persists across launches.

Setting `RCLONETRAY_LANG=ko` or `RCLONETRAY_LANG=en` before launch overrides both the
saved choice and the Windows display language for that launch. The installer's language
choice is independent and only affects setup, not the installed app.

The selected language covers every app-facing string: tray menu, hover text, status
window, notifications, error messages, and diagnostic log sentences. For example, the
resolved executable is logged under `rclone executable:` in English and
`rclone 실행 파일:` in Korean.

### rclone executable lookup

RcloneTray looks for `rclone.exe` beside the app, then on `PATH`, then in the per-user
WinGet Links directory. A symbolic link such as
`%LOCALAPPDATA%\Microsoft\WinGet\Links\rclone.exe` is resolved to its real target under
`WinGet\Packages\Rclone.Rclone_...\rclone.exe` before starting it. This is required because
an installer-hosted child process can receive Win32 error 448 ("untrusted mount point") when
starting through the WinGet link directly. If Windows blocks link resolution in that
process too, the locator searches the WinGet package directory for `rclone.exe`. The actual
executable path is logged under the localized `rclone executable:` / `rclone 실행 파일:`
prefix.

## Lifecycle and recovery

- **Start:** about 0.75 seconds after launch, RcloneTray starts rclone with the arguments
  above. A mount started from the command line is not listed by `mount/listmounts`; the app
  verifies `vfs/stats` for the configured VFS and the accessibility of the drive root.
- **Monitor:** every 3 seconds. Missing VFS responses or an unreachable drive produce an
  orange state; repeated failures trigger a restart. A warning that clears on the next
  check returns to the normal state silently, without a recovery balloon. Cleanup uses `core/quit` for this
  app-owned CLI mount (not `mount/unmount`, which returns "mount not found" for it), and
  falls back to terminating the Job Object if needed.
- **Unexpected exit:** if rclone exits or another program kills it, the app logs the exit
  code and schedules a restart at 2 → 5 → 15 → 30 → 60 seconds. A mount that stays stable
  for 2 minutes resets the backoff. Choosing **mount stop** stops the monitor's automatic
  retries until you start it again.
- **Crash safety:** rclone is assigned to a Job Object with `KILL_ON_JOB_CLOSE`. If
  RcloneTray crashes or is ended from Task Manager, Windows also ends rclone and its child
  processes and releases the drive.
- **Normal exit:** `core/quit` asks rclone to exit and release the drive; if it has not
  exited within 5 seconds, the Job Object is terminated.

## RC API and security scope

RcloneTray runs rclone with `--rc-no-auth` on `127.0.0.1:5572`. The code refuses a
non-loopback RC address, but an unauthenticated loopback RC is reachable by other programs
running as the same user on this computer. Do not expose this port through port forwarding,
a proxy or a firewall rule. If that local trust model is not acceptable, remove
`--rc-no-auth` and add rclone RC authentication to the client before using it. The app only
calls `vfs/stats`, `vfs/queue`, `core/stats` for telemetry and `core/quit` for shutdown.
It never adds `mount/listmounts` or `mount/unmount` calls; those do not work for a
CLI-launched VFS mount.

## Build from source

Prerequisites: .NET 10 SDK with the Windows Desktop targeting pack, and Inno Setup 6.7+
for the installer.

1. Open `RcloneTray.sln` in Visual Studio, choose **Release**, and build. Run it from a
   non-elevated Visual Studio or executable.
2. Or build the lightweight installer from PowerShell:

   ```powershell
   pwsh -ExecutionPolicy Bypass -File .\scripts\build-installer.ps1
   ```

   This publishes the framework-dependent win-x64 app to `artifacts\publish\win-x64`, runs
   Inno Setup and writes the installer plus `.sha256` under `dist\`.
3. For a portable bundle that includes the .NET 10 Desktop Runtime:

   ```powershell
   pwsh -ExecutionPolicy Bypass -File .\scripts\build-installer.ps1 -SelfContained
   ```

   The output is named `dist\RcloneTray-Setup-1.3.0-win-x64-self-contained.exe` (larger,
   around 35 MB). Only the framework-dependent installer is attached to the GitHub release.

There are no NuGet packages. The project targets `net10.0-windows`. The embedded
`app.manifest` requests `asInvoker` and declares a valid `urn:schemas-microsoft-com:asm.v2`
`trustInfo` namespace; `mt.exe` validation is part of manual release checks.

## Release verification

Tested with rclone v1.76.1 on Windows 11 x64 during this release:

- the Windows display language resolved to Korean. The catalog test covered all 158 string
  properties and 76 formatted methods in both languages, and verified that English output
  contains no Hangul;
- the status window and tray menu showed `v1.3.0`. A fake rclone and local control server
  exercised `Starting → Mounted → Degraded → Mounted` and confirmed that no extra recovery
  notification appeared, while `Degraded` and `Mounted` status text refreshed immediately
  in English and Korean;
- in a test tray context, choosing English from **Language** rebuilt the menu, tooltip,
  status text and open status window in English; choosing Korean switched them back
  immediately. The selection was stored in `HKCU\Software\RcloneTray\Language` and
  survived the next initialization;
- the published exe's embedded manifest parses and passes `mt.exe -validate_manifest`;
- the v1.3.0 installer ran silently and installed all four payload files into
  the default per-user installation folder; every installed file matched the published bytes. The uninstall
  entry read `RcloneTray 1.3.0`, the startup registration kept the existing executable path,
  and the installed tray app then mounted `X:` and answered `vfs/stats`.

The isolated English/Korean install-uninstall checks and the local test-remote upload
progress runs from v1.2.0 were not repeated for this release. Not verified: arbitrary
third-party rclone remotes, non-x64 Windows, Windows 10 machines, an actual non-Korean
Windows installation (English output was exercised with `RCLONETRAY_LANG=en`, the test
tray context's language switch and language-ID unit checks), authenticated RC, or upload
progress for multipart server-side copy operations that rclone reports differently. The
code uses public rclone RC fields; check your rclone version if the queue/state looks
unexpected.

## Project layout

```text
RcloneTray.sln
src/RcloneTray/
  Program.cs                    entry point, elevation refusal, single-instance mutex
  TrayApplicationContext.cs     tray icon, tooltip, menu, notifications, status form lifecycle
  StatusForm.cs                 live full status window opened by double-click
  StatusPresentation.cs         byte/speed/ETA text and tray tooltip formatting
  TrayIconRenderer.cs           runtime-drawn status/progress tray icons
  SyncProgressTracker.cs        current upload-batch progress, speed and ETA tracker
  ServiceStatus.cs              mount, sync and VFS status records
  RcloneMountService.cs         start/stop/restart, health monitoring, sync telemetry, backoff
  RcloneRcClient.cs             local RC HTTP client
  RcloneRcModels.cs             RC request/response models and JSON source-generation context
  RcloneCommandBuilder.cs       rclone argument builder
  RcloneLocator.cs              resolves rclone.exe (PATH, WinGet links, package fallback)
  StartupRegistration.cs        HKCU Run registration
  NativeMethods.cs              Job Object / icon P/Invoke
  SafeJobHandle.cs              Job Object handle cleanup
  TrayOptions.cs                defaults and validation
  AppSettings.cs                per-user registry settings (cache, mount, logging)
  OptionsForm.cs                options dialog
  TrayLog.cs                    opt-in diagnostics log
  AppVersion.cs                 executable version string
  Ui.cs                         UI language selection, persistence and override
  UiStrings.cs                  typed two-language string contract
  EnglishUiStrings.cs           English menu, tooltip, status, notice and log strings
  KoreanUiStrings.cs            Korean menu, tooltip, status, notice and log strings
  app.manifest                  asInvoker + compatibility manifest
  Assets/RcloneTray.ico         app and installer icon
installer/
  RcloneTray.iss                Inno Setup script
  BEFORE-INSTALL.txt            Korean pre-install checklist
  BEFORE-INSTALL-en.txt         English pre-install checklist
scripts/
  build-installer.ps1           release publish (framework-dependent default), Inno Setup compile, SHA-256
  generate-icon.py              icon generator
docs/images/                    tray icon previews
```

## 라이선스

[![License: MITNC-1.0](https://img.shields.io/badge/License-MITNC--1.0-red.svg)](https://github.com/the-shop/mitnc/blob/v1.0/LICENSE)

이 프로젝트는 **MIT + NO CLAUDE License (MITNC-1.0)** 로 배포합니다. 전문은 [LICENSE](LICENSE)에 있습니다.

MITNC-1.0은 MIT식 사용·수정·재배포·판매 권한을 모두에게 주되, Anthropic, PBC와 그 계열사·대리인·크롤러·학습·평가 파이프라인 등(Excluded Party)에게는 이 작업물에 대한 어떤 권리도 허용하지 않는 소스 공개(source-available) 라이선스입니다. OSI 오픈 소스 인증 라이선스는 아닙니다.
