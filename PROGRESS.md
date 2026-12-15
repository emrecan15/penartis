# penflow 1.0.0 · release candidate

All four planned phases implemented. Windows x64 self-contained installer and portable ZIP are unsigned. Phase 4 added rotated ellipse fitting, ink coverage for concave lassos, tapered stroke hits, dot pressure and release endpoint fixes, capture interruption handling, resume recovery, per-monitor popover positioning and a shared app/tray icon. Logs rotate at 1 MiB. History keeps original edits while detached visuals can be collected.

## Validation

Release build passed with zero warnings or errors. All 74 xUnit cases passed including the original 60. Verified checksum, extracted ZIP launch, per-user install, same-version upgrade, Start Menu entry, uninstall and preferences preservation. Both copies loaded their bundled runtime on a development PC.

Matched desktop smoke runs used 12 settings cycles and 845 input messages. The toolbar appeared after 684 / 690 ms before / after. Input mean and p95 were 0.0500 / 0.1087 ms before and 0.0409 / 0.0721 ms after. Render preparation mean and p95 were 0.1655 / 0.8116 ms before and 0.1507 / 0.5791 ms after. Allocations fell from 28.18 to 21.42 MiB. CPU time was 6.69 / 6.05 s, with 0 ms recorded in both three-second idle samples. Private memory was 184.2 / 184.5 MiB, working set 259.3 / 259.8 MiB and handles 1,909 / 1,913. Peak two strokes, zero at exit. These single-run figures exclude display latency.

- Six rounds each at 1,000, 3,000 and 10,000 mixed annotations exercised pressure, geometry, text, lasso transforms, erasing, history, boards and WPF bitmap rendering. The 10,000 item runs took 430–437 ms to flush and render a full scene and 283–341 ms for both transforms after warmup. Private memory varied from 236 to 323 MiB with 505 handles. The initial single-run transform comparison was 2,257 to 500 ms after replacing visuals in place.
- A separate 48-cycle UI check exercised themes, language, settings, presets, popovers and collapse. Handles held at 1,535. Only one closed window remained reachable at the final sample without forced collection. Private memory reached 174.4 MiB and finished at 168.8 MiB. Extended usage exceeds the 150 MiB target.
- Verified desktop hit targets, unchanged foreground, real Windows shortcut registration and conflict recovery, Ctrl+Z scope, synthetic drawing, laser expiry, text and capture cancellation. Inspected rendered English and Turkish controls in light and dark modes.

## Open checks

Test physical XP-Pen, Wacom and Huion pressure, hover and express keys, 144 Hz presentation, real mixed-DPI changes and monitor hotplug, sleep/resume, startup at sign-in, clipboard targets and clean Windows 10/11 machines without a development runtime. No signing or sustained frame-rate claim.
