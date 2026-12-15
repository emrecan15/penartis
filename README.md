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

Drag the grip to move the toolbar. Select a pen or eraser again for quick settings, or press the color swatch for the current tool. Use **More** to rotate, manage presets or exit. The minus button collapses the toolbar. **Alt+Shift+B** toggles visibility. Click the tray icon or run penflow again to recover the toolbar.

The following shortcuts are defaults. Hold **Alt+Shift** and press **D** to toggle drawing, **M** for Mouse Mode, **P** for pen, **H** for highlighter, **E** for stroke eraser, **C** to clear, **V** for visibility or **G** for Ghost Mode. Visibility returns to Mouse Mode. Toggle Ghost again to restore the previous tool. Use **Ctrl+Z/Y** while drawing. Hover over a yellow exclamation mark for shortcut conflicts.

- Hold the pen still for half a second after drawing a shape. Drag to adjust a recognized shape before releasing. The shapes menu offers six shapes. Hold **Shift** to constrain or press **Esc** to cancel.
- Choose marker, eraser, lasso or text on the toolbar. Compact mode places marker, text and clear under **More**. Loop around annotation centers, drag inside to move or drag a corner to scale. Use **Ctrl+D** to duplicate, **Delete** to remove or **Esc** to deselect.
- With Text selected, click to insert or edit. Use **Enter** for new lines and **Ctrl+Enter** to apply. Applying empty text deletes the annotation.
- The monitor menu switches boards. Choose Laser, Fading Ink or Spotlight in the presentation menu, then select the swatch to adjust lifetime, diameter or darkness.
- Use the camera menu to save PNGs or enable clipboard copying. Choose all screens, the toolbar monitor, a dragged region or transparent ink only. **Esc** cancels a region.

## Customize

Open the gear for English or Turkish, light, dark or system colors, left-handed placement, toolbar sizing, Windows startup and keyboard mappings. In **Pen & tablet**, drag the response curve and try new strokes in the test pad. Mouse input has no pressure. Use **Drawing tools** to save named presets and custom colors.

Select a shortcut and press the new combination. Backspace clears a binding and Esc cancels. Map tablet buttons to the same combinations in the tablet driver. Undo and redo stay local to drawing mode. Text editing and settings suspend global commands.

Local preferences, a backup and diagnostics live in `%LOCALAPPDATA%\penflow`. Ink stays in memory for the current session.
