# Penartis

[![Get it from Microsoft](https://get.microsoft.com/images/en-us%20dark.svg)](https://apps.microsoft.com/detail/9p8wnpmg1zb7)

[![Stable release](https://img.shields.io/github/v/release/emrecan15/penartis?label=Windows%20x64)](https://github.com/emrecan15/penartis/releases/latest)

GitHub Releases: **[Download installer](https://github.com/emrecan15/penartis/releases/latest/download/penartis-setup-x64.exe)** · **[Portable ZIP](https://github.com/emrecan15/penartis/releases/latest/download/penartis-portable-x64.zip)** · [SHA-256](https://github.com/emrecan15/penartis/releases/latest/download/SHA256SUMS.txt)

Penartis is a Windows desktop annotation app by **Emre Can**. Draw over a presentation, mark up a document or switch to a blank board without leaving the app you're using.

[Project website and trailer](https://emrecan15.github.io/penartis/) · [Privacy policy](https://emrecan15.github.io/penartis/privacy/) · [Türkçe](https://emrecan15.github.io/tr/penartis/)

## See it in action

[![Draw and highlight over a presentation](https://emrecan15.github.io/penartis/01-annotate.webp)](https://emrecan15.github.io/penartis/draw.mp4)

[Watch the eight-second demo](https://emrecan15.github.io/penartis/draw.mp4) · [Watch shape recognition and lasso selection](https://emrecan15.github.io/penartis/shapes.mp4)

<p>
  <img src="https://emrecan15.github.io/penartis/06-blackboard.webp" width="48%" alt="Explaining an orbit on the blackboard">
  <img src="https://emrecan15.github.io/penartis/07-appearance.webp" width="48%" alt="Dark theme and custom accent picker">
</p>

## Key features

- Write with a mouse or pressure-sensitive pen. Adjust the pressure curve on a live test pad.
- Highlight text, draw shapes and move or resize annotations with the lasso.
- Switch between the desktop, whiteboard and blackboard with separate undo histories.
- Guide presentations with a laser pointer, spotlight or fading ink.
- Save a PNG or copy a capture to the clipboard.

## Download and installation

Penartis – Screen Pen is officially available on the Microsoft Store. [Get it from Microsoft Store](https://apps.microsoft.com/detail/9p8wnpmg1zb7).

For a standalone installer or portable ZIP, choose a Windows x64 package from [GitHub Releases](https://github.com/emrecan15/penartis/releases). The installer defaults to `%LOCALAPPDATA%\Programs\penartis`. Both desktop editions use `%LOCALAPPDATA%\penartis` for settings, imported cursors and diagnostics. Earlier installations and profiles stay separate. Exit other annotation apps before starting Penartis to avoid shortcut conflicts.

- **Installer** — Run `penartis-setup-x64.exe` and open **Penartis** from Start. To upgrade, exit Penartis from the tray and run the new installer.
- **Portable** — Extract all of `penartis-portable-x64.zip` and open `penartis.exe` in the extracted folder.

Both editions include the .NET runtime and share your Windows user preferences. Export any drawings you want to keep before exiting. The packages are unsigned, so Windows SmartScreen may show a warning. Compare the download's SHA-256 hash with `SHA256SUMS.txt` from the same release.

## Essential shortcuts

| Action | Default shortcut |
| --- | --- |
| Toggle drawing | Alt + Shift + D |
| Return to Mouse Mode | Alt + Shift + M |
| Pen, highlighter or eraser | Alt + Shift + P, H or E |
| Show or hide the toolbar | Alt + Shift + B |
| Undo or redo while drawing | Ctrl + Z or Ctrl + Y |

Customize shortcuts in **Settings → Keyboard shortcuts**. To change the pen cursor, open **Settings → Pen & tablet** and choose Default, Crosshair or a custom `.cur` or `.ani` file.

## Accent colors

In [Settings → Appearance](docs/screenshots/appearance.png), select a preset or choose **+** to preview a custom color with the palette, sliders, HEX or RGB. Choose **Apply** to save it or **Cancel** to discard it. To edit an existing custom color, select its pencil icon. **Reset to default** previews Soft Amber (`#F2B66D`). Your pen colors and saved accents carry over when you upgrade.

## System requirements

Windows 10 or 11 (x64). For pressure sensitivity, enable Windows Ink in your tablet driver.

## Technology stack

C#, .NET 10, WPF and the Windows pointer APIs. The installer uses Inno Setup 6.

## Build from source

Install the .NET 10 SDK on Windows and run these commands from the repository root.

```powershell
dotnet build penartis.sln -c Release
dotnet test penartis.sln -c Release --no-build
dotnet run --project src/penartis -c Release --no-build
```

With Inno Setup 6 installed, run `.\scripts\release.ps1` to build both packages and checksums in `artifacts\release`.

## Support development

If Penartis helps you, you can support its development. Contributions are entirely optional. All features remain free.

[![Buy me a coffee](https://img.shields.io/badge/Buy_me_a_coffee-FFDD00?logo=buymeacoffee&logoColor=222222)](https://buymeacoffee.com/emrecan15)
