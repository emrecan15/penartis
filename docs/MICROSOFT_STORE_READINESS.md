# Penartis 1.0.1 · Microsoft Store readiness

**Phase 03.5 — development prototype only.** MakeAppx and payload validation passed. In Phase 03, Windows blocked local development registration (0x80073CFF). Packaged launch, behavior and certification remain unverified.

## Build and install locally

Run from the repository root on Windows x64 with PowerShell 7 and the .NET 10 SDK. The [build script](../scripts/msix/build.ps1) restores Microsoft Windows SDK BuildTools, publishes a self-contained app, copies the official PNG logos, packs and checks the archive. No installed .NET runtime is required on the target PC.

```powershell
pwsh -File ./scripts/msix/build.ps1
# artifacts/msix/penartis-1.0.1-dev-x64.msix
```

The [MSIX workflow](../.github/workflows/msix.yml) runs manually or on relevant main pushes. It uploads the unsigned development artifact `penartis-msix-dev-x64` to Actions only. The development identity is `penflow.Development` with publisher `CN=PenFlow Development`. Support stays visible in unpackaged editions. MSIX omits the button unless built with `-EnableSupport` pending policy review.

For a test installation, use a disposable test PC that allows sideloading. Follow [Microsoft's certificate guidance](https://learn.microsoft.com/en-us/windows/msix/package/create-certificate-package-signing). The following signs a copy with a non-exportable test key. Run as the build user, with elevation only for the machine trust step. Trust only your own test certificate on the test PC.

```powershell
$cert = New-SelfSignedCertificate -Type CodeSigningCert -Subject 'CN=PenFlow Development' -KeyExportPolicy NonExportable -CertStoreLocation Cert:\CurrentUser\My
$dir = (Resolve-Path ./artifacts/msix).Path
Export-Certificate -Cert $cert -FilePath "$dir/dev.cer"
$tool = Get-Item "$HOME/.nuget/packages/microsoft.windows.sdk.buildtools/10.0.28000.3231/bin/*/x64/signtool.exe"
Copy-Item "$dir/penartis-1.0.1-dev-x64.msix" "$dir/test.msix"
& $tool.FullName sign /fd SHA256 /sha1 $cert.Thumbprint "$dir/test.msix"
if ($LASTEXITCODE) { throw 'Signing failed' }

# Elevated PowerShell, from the repository root
Import-Certificate -FilePath ./artifacts/msix/dev.cer -CertStoreLocation Cert:\LocalMachine\TrustedPeople

# Standard user, after exiting other Penartis editions
Add-AppxPackage -Path ./artifacts/msix/test.msix
$pkg = Get-AppxPackage -Name penflow.Development
Start-Process explorer.exe "shell:AppsFolder\$($pkg.PackageFamilyName)!PenFlow"
# After testing and backing up local data, exit Penartis and run
# Remove-AppxPackage -Package $pkg.PackageFullName
```

Remove the test certificate from Trusted People by its exact thumbprint after testing. Adjust the SDK path for a custom NuGet cache. For a production build supply all three values from Partner Center together. No production credentials or signing material are stored here.

```powershell
./scripts/msix/build.ps1 -IdentityName $name -Publisher $publisher -PublisherDisplayName $displayName
# artifacts/msix/penartis-1.0.1-store-x64.msix
```

## Current distribution

- [penflow.csproj](../src/penflow/penflow.csproj) builds one x64 `net10.0-windows` WPF WinExe with Windows Forms tray support and no third-party runtime dependencies. One xUnit project covers the app. Product and title are Penartis, company is Emre Can and version is 1.0.1. [app.manifest](../src/penflow/app.manifest) declares PerMonitorV2 DPI awareness only. It supplies no Store identity.
- README targets Windows 10/11 x64. Inno accepts x64-compatible Windows 10.0 or later. There is no native Arm64 or x86 build. The installer floor does not prove support for every Windows 10 build. Check the [.NET 10 servicing matrix](https://learn.microsoft.com/en-us/dotnet/articles/core/install/windows) and Store availability on each target edition. Microsoft limits current Windows 10 runtime support to specific LTSC/Enterprise releases.
- [CI](../.github/workflows/ci.yml) restores, builds and tests on Windows. The [distribution workflow](../.github/workflows/release.yml) runs manually or on `v*` tags, tests and uploads artifacts. [release.ps1](../scripts/release.ps1) publishes self-contained `win-x64`, checks metadata and produces an unsigned per-user [Inno Setup EXE](../scripts/penflow.iss), portable ZIP and SHA-256 checksums. Neither channel needs to change. The unsigned installer cannot go directly through the Store's EXE route under [policy 10.2.9](https://learn.microsoft.com/en-us/windows/apps/publish/store-policies).

## Compatibility and required packaged tests

Source paths below are relative to [src/penflow](../src/penflow). **Keep** means try the existing implementation first. The manual checks and WACK are deferred to Phase 05.

| Area | Confirmed implementation | Recommendation and manual acceptance check |
| --- | --- | --- |
| Overlay and Ghost Mode | `Overlay/Surface.cs` creates transparent, topmost, nonactivating tool windows. Mouse Mode sets `WS_EX_TRANSPARENT`. `ViewModels/Tools.cs` hides ink and switches to Mouse for Ghost, then restores the prior tool. | **Keep.** Draw over another app without stealing focus. Verify click-through, Ghost restore, boards, fullscreen transitions and recovery after lock. Do not promise access to protected desktops. |
| Shortcuts and hooks | `Services/Shortcuts.cs` uses `RegisterHotKey` with mode-dependent registrations. WPF message hooks attach to Penartis windows in Surface, Toolbar and Tablet. No injected hook or global keyboard listener was found. | **Keep.** Test conflicting bindings, shortcut recording, drawing-only Ctrl+Z/Y and Escape, release on exit and return to Mouse with Alt+Shift+M. Confirm other apps regain their keys. |
| Tray and activation | `Services/Tray.cs` uses `NotifyIcon`. Closing can hide the toolbar. `App.cs` gates all editions with the existing session mutex. A second mutex identifies the desktop or package family before toolbar recovery. | **One owner per session.** Other editions exit silently to avoid competing shortcuts and overlays. If both start at login, the first wins. Exit before switching. Check both orders, hidden toolbar recovery, simultaneous starts, Explorer restart and the Inno mutex. Older builds lack the new guard. |
| Sign-in | `Services/Local.cs` writes the quoted process path to HKCU's Run key on opt-in. MSIX uses a disabled-by-default [startup task](https://learn.microsoft.com/en-us/uwp/api/windows.applicationmodel.startuptask) and reads OS state on page entry and reactivation. | **Verify** opt-in, opt-out, sign-in, user and policy blocks, update and uninstall. No startup setting migrates. |
| Capture and files | `App.TakeShot` uses `Services/Capture.cs` for GDI BitBlt with layered windows or a clean WPF annotation render. It calls `Clipboard.SetImage` or writes a chosen PNG via SaveFileDialog. | **Keep.** Check all screens, toolbar monitor, region and transparency with mixed scaling. Verify toolbar exclusion, cancellation, protected content, denied writes, busy clipboard and paste into another app. |
| Pen and displays | `Input/PointerInput.cs` uses WM_POINTER pen history and optional pressure, filters promoted mouse events and supports ordinary mouse input. WPF stylus promotion is disabled. `App.Displays` rebuilds monitor surfaces on display change and resume. | **Keep.** Test real Windows Ink hardware, hover, pressure, test pad, cursor imports and capture loss. Verify negative origins, 100%/150% scaling, monitor removal, sleep and toolbar placement. No driver or service ships with Penartis. |
| Storage and uninstall | `Local.cs` replaces settings via a temporary file and backup. `Services/PenCursor.cs` prunes imported copies. Logs rotate. All share Local AppData. `Views/Design.cs` reads HKCU theme settings. No install-directory writes or HKLM changes found in the app. | **Verify isolation.** Test System theme, About links and log-folder visibility from Explorer. Verify backup recovery, cursor retention and exported PNG survival. |

### Protect existing users' files

The current installer removes its own matching Run value on uninstall and leaves `%LOCALAPPDATA%\penflow`. Deleting a portable folder performs no cleanup. Under [MSIX virtualization](https://learn.microsoft.com/en-us/windows/msix/desktop/flexible-virtualization), Windows versions after 1809 can redirect new AppData files but modify existing files in place. An existing install could therefore split primary, temporary and backup files or expose shared cursors to pruning. Private package data normally disappears on uninstall.

MSIX keeps settings, backups, cursors and logs in `%LOCALAPPDATA%\Packages\<family>\LocalState\penflow`. Normal same-family updates retain these files. Back up before reset or uninstall. No migration is implemented. A future opt-in import should copy preferences and referenced cursors without inheriting startup consent or pruning the source. Verify unchanged desktop file hashes across the package lifecycle.

## Store submission requirements

1. **Packaging.** The prototype uses a separate Windows SDK [MakeAppx staging step](https://learn.microsoft.com/en-us/windows/msix/desktop/desktop-to-uwp-manual-conversion) over a fresh self-contained Release publish. Check redistribution notices before submission. The Windows.Desktop x64 manifest targets build 19041 or later for `packagedClassicApp` and `mediumIL`. Validate the minimum on hardware. Earlier targets require the legacy entry-point form. Keep the GitHub jobs independent and rebuild for runtime security updates.
2. **Identity and signing.** Confirm developer enrollment for the reserved name **Penartis – Screen Pen**. Copy [Partner Center identity values](https://learn.microsoft.com/en-us/windows/apps/publish/view-app-identity-details) exactly for Identity Name, Publisher and PublisherDisplayName. Confirm the reserved display name and package family name. Do not derive the publisher from assembly metadata. The application ID is `PenFlow` and package version is `1.0.1.0`. Keep the fourth field zero and increase versions for updates. Use a trusted matching test certificate locally. The [Store accepts single-architecture MSIX and handles distribution signing](https://learn.microsoft.com/en-us/windows/apps/publish/publish-your-app/msix/app-package-requirements).
3. **Permissions.** Declare and justify [restricted runFullTrust](https://learn.microsoft.com/en-us/windows/apps/package-and-deploy/app-capability-declarations) in submission options for WPF, desktop HWNDs, Win32 input, tray and GDI. This runs as the interactive user without elevation. No evidence warrants UIAccess, broad filesystem access, virtualization exemptions or Windows.Graphics.Capture capabilities. The latter apply to different APIs. Validate the manifest against the selected SDK.
4. **Listing.** The package uses the official 44, 50 and 150 px PNGs. Add scale variants as needed. The ICO contains ten sizes from 16 to 256 px. Existing README crops are at most 884 px wide. Supply at least one [desktop screenshot of 1366 × 768 or larger](https://learn.microsoft.com/en-us/windows/apps/publish/publish-your-app/screenshots-and-images). Prepare English and Turkish descriptions, support contact, category, age rating answers, markets, free pricing and availability.
5. **Privacy and support.** [Store policies 10.5, 10.7 and 10.8.2](https://learn.microsoft.com/en-us/windows/apps/publish/store-policies) apply. Win32 requires a public privacy URL in Partner Center even with local processing. Finalize the [draft](PRIVACY_POLICY_DRAFT.md) with a private contact, effective date and verified Store paths and deletion behavior. Review personal data in plaintext logs and presets against 10.5.4, minimize error details and resolve protection needs. The optional Buy Me a Coffee link grants no benefits. Browser checkout alone does not establish compliance with donation payment requirements. Verify provider, authentication, confirmation and payment safeguards with Microsoft before inclusion, or omit the link from the Store edition pending clearance.
6. **Certification.** Explain opt-in startup, tray lifetime, local window hooks, shortcut scope and user-triggered screen capture in reviewer notes. Give a mouse-only walkthrough from Alt+Shift+D through drawing, Ghost, Mouse, capture and tray Exit. No account required. These notes support testing and consent review under policies 10.2–10.4. Run all applicable [Windows App Certification Kit desktop package tests](https://learn.microsoft.com/en-us/windows/uwp/debug-test-perf/windows-app-certification-kit) on the Release candidate and retain the reports. Local testing is recommended and does not replace [Store security, technical and content review](https://learn.microsoft.com/en-us/windows/apps/publish/publish-your-app/app-certification-process).

## Licensing

No tracked project license, SPDX grant or licensing terms were found. Public source alone [does not grant general reuse rights](https://choosealicense.com/no-permission/). If open sourcing is intended, [MIT](https://choosealicense.com/licenses/mit/) permits commercial reuse with notice retention. [Apache-2.0](https://choosealicense.com/licenses/apache-2.0/) adds an express patent grant and change and notice obligations. Neither was selected. Confirm rights to code, artwork and bundled dependencies before distribution. A public source license is a separate owner decision.
