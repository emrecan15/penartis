# penflow

Annotate a Windows desktop, whiteboard or blackboard with a mouse or Windows Ink pen. Each board keeps separate ink and undo history for the session.

## Build and run

Use Windows 10/11 x64, the .NET 10 SDK and NuGet access for the first restore. Run in PowerShell at the repository root.

```powershell
dotnet restore penflow.sln
dotnet build penflow.sln -c Release --no-restore
dotnet test penflow.sln -c Release --no-build
dotnet run --project src/penflow -c Release --no-build
```

## Controls

Drag the top grip to move the toolbar. Hold **Alt+Shift** and press **D** to toggle drawing, **M** for Mouse Mode, **P** for pen, **H** for highlighter, **E** for stroke eraser, **C** to clear, **V** for visibility or **G** for Ghost Mode. Visibility returns to Mouse Mode. Toggle Ghost again to restore the previous tool. Use **Ctrl+Z/Y** while drawing. Hover over a yellow exclamation mark for shortcut conflicts.

- Hold the pen still for half a second after drawing a shape. Drag to adjust a recognized shape before releasing. The triangle menu offers six shapes. Hold **Shift** to constrain or press **Esc** to cancel.
- Open the grid menu for marker, eraser modes, lasso and text. Loop around annotation centers, drag inside to move or drag a corner to scale. Use **Ctrl+D** to duplicate, **Delete** to remove or **Esc** to deselect.
- With Text selected, click to insert or edit. Use **Enter** for new lines and **Ctrl+Enter** to apply. Applying empty text deletes the annotation.
- The screen menu switches boards and offers Spotlight, Laser and Fading Ink. Width and opacity control spotlight diameter and darkness. Reopen the menu with a temporary tool selected to change its lifetime.
- Use the camera menu to save PNGs or enable clipboard copying. Choose all screens, the toolbar monitor, a dragged region or transparent ink only. **Esc** cancels a region.

Exit with X. After first exit edit `%LOCALAPPDATA%\penflow\settings.json` while closed. `HoldMs` accepts 200–3000. `Minimum` sets the pressure floor, `Curve` sets the pressure exponent (0.1–5), and `Smoothing` ranges from 0 to 1. Tool presets persist separately. Diagnostics go to `penflow.log` in the same folder.
