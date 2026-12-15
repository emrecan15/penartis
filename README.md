# penflow

Annotate a Windows desktop, whiteboard or blackboard with a mouse or Windows Ink pen. Each board keeps separate ink and undo history for the session.

## Install or run portable

Windows 10/11 x64. Both packages include the .NET 10 Windows desktop runtime. Close penflow from the tray before upgrading, uninstalling or switching copies. Export any ink you want to keep before exiting.

- **Installer** — run `penflow-setup-x64.exe` as your Windows user. Open penflow from Start. The desktop shortcut is optional. Uninstall through Windows Settings → Apps.
- **Portable** — extract all of `penflow-portable-x64.zip` to a folder and open `penflow.exe` there. Keep its runtime files together. Both editions share per-user settings.

These builds are unsigned and Windows SmartScreen may show a warning. Verify the source and compare `Get-FileHash .\penflow-setup-x64.exe -Algorithm SHA256` or the ZIP hash against `SHA256SUMS.txt`.

## Build and run

Use Windows 10/11 x64, the .NET 10 SDK and NuGet access for the first restore. Run in PowerShell at the repository root.

```powershell
dotnet restore penflow.sln
dotnet build penflow.sln -c Release --no-restore
dotnet test penflow.sln -c Release --no-build
dotnet run --project src/penflow -c Release --no-build
```

## Controls

Drag the grip to move the toolbar. Select a pen or eraser again for quick settings, or press the color swatch for the current tool. Use **More** to rotate, manage presets or exit. The minus button collapses the toolbar. **Alt+Shift+B** toggles visibility. Click the tray icon or run penflow again to recover the toolbar.

The following shortcuts are defaults. Hold **Alt+Shift** and press **D** to toggle drawing, **M** for Mouse Mode, **P** for pen, **H** for highlighter, **E** for stroke eraser, **C** to clear, **V** for visibility or **G** for Ghost Mode. Visibility returns to Mouse Mode. Toggle Ghost again to restore the previous tool. Use **Ctrl+Z/Y** while drawing. Hover over a yellow exclamation mark for shortcut conflicts.

- Hold the pen still for half a second after drawing a shape. Drag to adjust a recognized shape before releasing. The shapes menu offers six shapes. Hold **Shift** to constrain or press **Esc** to cancel.
- Choose marker, eraser, lasso or text on the toolbar. Compact mode places marker, text and clear under **More**. Loop around annotation centers or most of a stroke, drag inside to move or drag a corner to scale. Use **Ctrl+D** to duplicate, **Delete** to remove or **Esc** to deselect.
- With Text selected, click to insert or edit. Use **Enter** for new lines and **Ctrl+Enter** to apply. Applying empty text deletes the annotation.
- The monitor menu switches boards. Choose Laser, Fading Ink or Spotlight in the presentation menu, then select the swatch to adjust lifetime, diameter or darkness.
- Use the camera menu to save PNGs or enable clipboard copying. Choose all screens, the toolbar monitor, a dragged region or transparent ink only. **Esc** cancels a region.

## Customize

Open the gear for English or Turkish, light, dark or system colors, left-handed placement, toolbar sizing, Windows startup and keyboard mappings. In **Pen & tablet**, drag the response curve and try new strokes in the test pad. Mouse input has no pressure. Use **Drawing tools** to save named presets and custom colors.

Select a shortcut and press the new combination. Backspace clears a binding and Esc cancels. Map tablet buttons to the same combinations in the tablet driver. Undo and redo stay local to drawing mode. Text editing and settings suspend global commands.

Local preferences, a backup and diagnostics live in `%LOCALAPPDATA%\penflow`. Ink stays in memory for the current session.


## Tablet support and limitations

Enable Windows Ink in the tablet driver for pressure. Mouse input and drivers without pressure data use the selected width. There is no WinTab backend. Physical tablet models, mixed-DPI transitions and sustained 144 Hz operation require hardware validation. Recognition is conservative. Lasso resizing is proportional. Protected content and exclusive fullscreen windows may be absent in screenshots.

## Release and QA

Use Inno Setup 6 and the .NET 10 SDK on x64 Windows. After building and testing, run `.\scripts\release.ps1` to create the installer, ZIP and hashes in `artifacts\release`. Run `.\scripts\check-package.ps1` to verify checksums and portable startup. Add `-Install` on a clean Windows test account to exercise per-user install, upgrade and uninstall. The Windows distribution workflow builds artifacts on manual dispatch or a v-prefixed tag.

With penflow closed, run `.\scripts\smoke.ps1 -Cycles 12` from Windows PowerShell on a single primary display. It opens test windows, draws using synthetic messages, measures startup and resource use, and logs timing percentiles. The profile process uses defaults and skips preference saves. For repeated offscreen rendering and editing tests set `$env:PENFLOW_STRESS_ROUNDS=6` and run `dotnet test penflow.sln -c Release --filter FullyQualifiedName~StressTests --logger "console;verbosity=detailed"`.
