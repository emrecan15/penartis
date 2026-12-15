# penflow · Phase 3

Implemented the shared WPF design system, adjustable floating toolbar and launcher, popovers, HSV/HEX colors, named presets, pressure curve and test pad, seven settings sections, configurable shortcuts, tray recovery, optional startup, English and Turkish resources, and atomic settings backup. Phase 1 and 2 drawing functionality remains available.

## Validation

- .NET 10 Release build passed with zero warnings and errors. All 60 tests passed, including the original 41 and 19 customization cases.
- Captured and inspected actual WPF windows in both themes and languages. Corrected toolbar sizing, popover spacing and scrollbar contrast. Verified live language and theme changes and synthetic mouse input on the test pad.
- Repeated the Phase 2 Windows smoke workload twice. Desktop pixels and click-through hit targets, undo/redo, boards, Ghost Mode, erase, laser expiry, text and region dialog cancellation passed. An extended run also verified hiding the toolbar, second-launch recovery and settings dismissal.
- Each matched run processed 833 input messages. Means were 0.0669 and 0.0532 ms for input, 0.1696 and 0.1612 ms for render preparation. Private memory after dialogs was 149.1 and 148.8 MiB. The extended settings run measured 166.6 MiB. Three-second idle samples recorded 0 ms of process CPU time. These figures exclude presentation latency and do not establish sustained frame rate.

## Remaining checks

Verify physical XP-Pen, Wacom and Huion input with Windows Ink, pressure and express keys, real shortcut conflicts, tray and startup at sign-in, mixed-DPI placement and display changes, clipboard targets and 144 Hz responsiveness. Check longer sessions and memory after repeated settings visits. Recognition fits axis-aligned ellipses. Lasso uses annotation centers and uniform scaling. Protected content may be absent from screenshots.

Next is Phase 4 optimization, testing and release.
