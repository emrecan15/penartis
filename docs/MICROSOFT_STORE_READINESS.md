# Penartis 1.0.2 · Microsoft Store readiness

The [production configuration](../scripts/msix/store.psd1) uses Partner Center identity for **Penartis – Screen Pen**. The self-contained Windows desktop package includes the voluntary support link. The application version was increased with owner approval to avoid a historic draft. Store submission remains an owner action.

## Build and review

Use PowerShell 7 and the .NET 10 SDK on x64 Windows. The [build script](../scripts/msix/build.ps1) resolves MakeAppx through the SDK BuildTools download. It validates a fresh publish directory and writes unsigned packages under `artifacts/msix`.

```powershell
./scripts/msix/build.ps1 -Production
# Separate development package without the support flag
./scripts/msix/build.ps1
```

Use [the submission guide](store/SUBMISSION.md), [reviewer notes](store/CERTIFICATION.md), [validation results](store/VALIDATION.md) and [manual checks](store/CHECKLIST.md). A development test can use the separate development identity with `-EnableSupport` on an approved test device. Keep the production package unsigned for Microsoft and never distribute it through GitHub Releases.

## Current distribution

- [penartis.csproj](../src/penartis/penartis.csproj) builds one x64 `net10.0-windows` WPF WinExe with Windows Forms tray support and no third-party runtime dependencies. One xUnit project covers the app. Product and title are Penartis, company is Emre Can and version is 1.0.2. [app.manifest](../src/penartis/app.manifest) declares PerMonitorV2 DPI awareness only. It supplies no Store identity.
- README targets Windows 10/11 x64. Inno accepts x64-compatible Windows 10.0 or later. There is no native Arm64 or x86 build. The installer floor does not prove support for every Windows 10 build. Check the [.NET 10 servicing matrix](https://learn.microsoft.com/en-us/dotnet/articles/core/install/windows) and Store availability on each target edition. Microsoft limits current Windows 10 runtime support to specific LTSC/Enterprise releases.
- [CI](../.github/workflows/ci.yml) restores, builds and tests on Windows. The [distribution workflow](../.github/workflows/release.yml) runs manually or on `v*` tags, tests and uploads artifacts. [release.ps1](../scripts/release.ps1) publishes self-contained `win-x64`, checks metadata and produces an unsigned per-user [Inno Setup EXE](../scripts/penartis.iss), portable ZIP and SHA-256 checksums. Publication is opt-in from main. The unsigned installer cannot go directly through the Store's EXE route under [policy 10.2.9](https://learn.microsoft.com/en-us/windows/apps/publish/store-policies).

## Compatibility and required packaged tests

Source paths below are relative to [src/penartis](../src/penartis). **Keep** means try the existing implementation first. See the checklist for pending physical and installed-package tests.

| Area | Confirmed implementation | Recommendation and manual acceptance check |
| --- | --- | --- |
| Overlay and Ghost Mode | `Overlay/Surface.cs` creates transparent, topmost, nonactivating tool windows. Mouse Mode sets `WS_EX_TRANSPARENT`. `ViewModels/Tools.cs` hides ink and switches to Mouse for Ghost, then restores the prior tool. | **Keep.** Draw over another app without stealing focus. Verify click-through, Ghost restore, boards, fullscreen transitions and recovery after lock. Do not promise access to protected desktops. |
| Shortcuts and hooks | `Services/Shortcuts.cs` uses `RegisterHotKey` with mode-dependent registrations. WPF message hooks attach to Penartis windows in Surface, Toolbar and Tablet. No injected hook or global keyboard listener was found. | **Keep.** Test conflicting bindings, shortcut recording, drawing-only Ctrl+Z/Y and Escape, release on exit and return to Mouse with Alt+Shift+M. Confirm other apps regain their keys. |
| Tray and activation | `Services/Tray.cs` uses `NotifyIcon`. Closing can hide the toolbar. `App.cs` gates Penartis editions with the session mutex `Local\penartis.Desktop`. A second mutex identifies the desktop or package family before toolbar recovery. | **One owner per session.** Other editions exit silently to avoid competing shortcuts and overlays. If both start at login, the first wins. Exit before switching. Check both orders, hidden toolbar recovery, simultaneous starts, Explorer restart and the Inno mutex. Earlier product identities have separate mutexes and can compete for shortcuts. |
| Sign-in | `Services/Local.cs` writes the quoted process path to HKCU's Run key on opt-in. MSIX uses a disabled-by-default [startup task](https://learn.microsoft.com/en-us/uwp/api/windows.applicationmodel.startuptask) and reads OS state on page entry and reactivation. | **Verify** opt-in, opt-out, sign-in, user and policy blocks, update and uninstall. No startup setting migrates. |
| Capture and files | `App.TakeShot` uses `Services/Capture.cs` for GDI BitBlt with layered windows or a clean WPF annotation render. It calls `Clipboard.SetImage` or writes a chosen PNG via SaveFileDialog. | **Keep.** Check all screens, toolbar monitor, region and transparency with mixed scaling. Verify toolbar exclusion, cancellation, protected content, denied writes, busy clipboard and paste into another app. |
| Pen and displays | `Input/PointerInput.cs` uses WM_POINTER pen history and optional pressure, filters promoted mouse events and supports ordinary mouse input. WPF stylus promotion is disabled. `App.Displays` rebuilds monitor surfaces on display change and resume. | **Keep.** Test real Windows Ink hardware, hover, pressure, test pad, cursor imports and capture loss. Verify negative origins, 100%/150% scaling, monitor removal, sleep and toolbar placement. No driver or service ships with Penartis. |
| Storage and uninstall | `Local.cs` replaces settings via a temporary file and backup. `Services/PenCursor.cs` prunes imported copies. Logs rotate. All share Local AppData. `Views/Design.cs` reads HKCU theme settings. No install-directory writes or HKLM changes found in the app. | **Verify isolation.** Test System theme, About links and log-folder visibility from Explorer. Verify backup recovery, cursor retention and exported PNG survival. |

### Protect existing users' files

The current installer removes its own matching Run value on uninstall and leaves `%LOCALAPPDATA%\penartis`. Deleting a portable folder performs no cleanup. Under [MSIX virtualization](https://learn.microsoft.com/en-us/windows/msix/desktop/flexible-virtualization), Windows versions after 1809 can redirect new AppData files but modify existing files in place. An existing install could therefore split primary, temporary and backup files or expose shared cursors to pruning. Private package data normally disappears on uninstall.

MSIX keeps settings, backups, cursors and logs in `%LOCALAPPDATA%\Packages\<family>\LocalState\penartis`. Normal same-family updates retain these files. Back up before reset or uninstall. No migration is implemented. Verify unchanged desktop file hashes across the package lifecycle.

## Licensing

No tracked project license, SPDX grant or licensing terms were found. Public source alone [does not grant general reuse rights](https://choosealicense.com/no-permission/). If open sourcing is intended, [MIT](https://choosealicense.com/licenses/mit/) permits commercial reuse with notice retention. [Apache-2.0](https://choosealicense.com/licenses/apache-2.0/) adds an express patent grant and change and notice obligations. Neither was selected. Confirm rights to code, artwork and bundled dependencies before distribution. A public source license is a separate owner decision.
