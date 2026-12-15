# Phase 1 · Foundation and ink

Implemented the single-instance WPF app, local settings and exception log, per-monitor overlay, independent toolbar, mode shortcuts, Windows Ink history and mouse input, pressure and smoothing controls, cached drawing, highlighter, stroke eraser, undo/redo, clear and visibility. Added Windows CI on push and pull request.

## Local validation

- .NET SDK 10.0.405 Release build passed with zero warnings or errors. All 17 xUnit cases passed, including 3,000-stroke model replay, coordinate transforms, interrupted input and WPF pixel checks for highlighter overlap and rapid strokes.
- Desktop smoke test used synthetic mouse and command messages over a white Windows Forms window. Verified launch, pen/highlighter pixels, erase, undo/redo, hide/show and shutdown. Windows hit testing returned the underlying window through visible ink in Mouse Mode and the toolbar at its center in both modes.
- Last smoke run averaged 0.0528 ms per input message (492) and 0.2294 ms per rendering preparation batch (15). Private memory was 83.5 MiB at exit. WPF reported tier 2 with default render mode. These figures do not establish GPU use, presentation latency or sustained frame rate.

## Open checks and next work

Verify real keyboard shortcuts, toolbar drag and sliders, XP-Pen Deco 01 V3 pressure, hover and capture loss, Wacom/Huion, mixed-DPI monitor transitions, display changes and 144 Hz responsiveness. Profile long sessions with thousands of rendered strokes. Undo retains original samples for the session. Windows Ink is required for pen pressure. No WinTab backend.

Next is Phase 2 drawing tools as scoped in PROJECT_SPEC.md.
