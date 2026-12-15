# PenFlow

Draw on the Windows desktop with a mouse or Windows Ink pen. Phase 1 includes pressure-sensitive ink, a translucent highlighter, whole-stroke erasing and a floating toolbar.

## Build and run

Use Windows 10/11 x64, the .NET 10 SDK and NuGet access for the first restore. Run in PowerShell at the repository root.

```powershell
dotnet restore PenFlow.sln
dotnet build PenFlow.sln -c Release --no-restore
dotnet test PenFlow.sln -c Release --no-build
dotnet run --project src/PenFlow -c Release --no-build
```

## Controls

Start in Mouse Mode. Drag the toolbar by its top grip. Hold **Alt+Shift** and press **D** to toggle drawing, **M** to return to Mouse Mode, **P** for pen, **H** for highlighter, **E** for eraser, **C** to clear or **V** to hide/show ink. Visibility changes return to Mouse Mode. **Ctrl+Z/Y** work during drawing. Hover over a yellow exclamation mark for shortcut conflicts.

Exit with the toolbar X. Ink lasts for the session. Edit `%LOCALAPPDATA%\PenFlow\settings.json` while closed after first exit. PenWidth sets maximum diameter in desktop pixels. Minimum sets the pressure floor, Curve sets the pressure exponent (0.1–5), and Smoothing ranges from 0 to 1. Diagnostics go to PenFlow.log in the same folder.
