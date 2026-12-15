# penflow · Phase 2

Implemented lowercase project and executable names, independent presets, marker, two erasers, hold recognition, six shape tools, lasso transforms, editable text, boards, laser, fading ink, Ghost Mode, Spotlight and screen/PNG capture. The existing Windows settings path resolves case-insensitively. Legacy widths, colors and opacities initialize the matching presets.

## Local validation

- .NET 10 Release build passed with zero warnings or errors. All 41 xUnit cases passed, including the 17 Phase 1 cases.
- One model run created 3,000 strokes of 16 samples each in 29.38 ms. A swept point erase took 2.42 ms and a local lasso took 0.79 ms. A separate 1800×960 WPF offscreen render of 3,000 lines took 101.93 ms before PNG encoding.
- Synthetic Windows mouse and command messages verified launch, desktop pixels, click-through hit targets, undo/redo, visibility, whole and partial erase, Ghost Mode, boards, line drawing, laser expiry, text dialog cancellation, region save cancellation and shutdown.
- That run averaged 0.0516 ms per input message (833) and 0.1864 ms per preparation batch (87). Private memory reached 152.1 MiB after dialogs, slightly over target. The three-second idle sample recorded 0 ms of CPU time. These are short samples. Presentation latency, GPU use and sustained 144 Hz remain unverified.

## Open checks

Verify physical XP-Pen, Wacom and Huion input, actual hotkeys, toolbar menus, pressure and capture loss, mixed-DPI transitions, clipboard destinations, screen capture on multiple monitors and long-session memory. Windows Ink is required for pressure. Recognition is conservative and fits axis-aligned ellipses. Lasso uses annotation centers and uniform scaling. Text erases as a whole. Protected or exclusive fullscreen content may be absent in screenshots.

Next is Phase 3 UI and customization as scoped in PROJECT_SPEC.md.
