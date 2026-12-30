# Phase 05 and 05.5 — Store candidate and public distribution

- The owner approved 1.0.2 to preserve two earlier draft releases. The unsigned Store candidate passed MakeAppx checks. All 23 focused tests passed. [Validation](docs/store/VALIDATION.md) records both Windows installation blocks, unavailable WACK, outstanding hardware checks and the silent audio bitrate exception. Confirm external payment policy before submission.
- Published the [website](https://emrecan15.github.io/penartis/) and [English](https://emrecan15.github.io/penartis/privacy/) and [Turkish](https://emrecan15.github.io/tr/penartis/privacy/) policies. Verified HTTPS, both themes, mobile and desktop layouts, local media playback, formatting, type checks, five tests and production build.
- Added a clean Windows installation check, checksum verification and explicit stable release publishing to the distribution workflow. No Store publication.

# Phase 04 — Trailer and marketing assets

- Added the [isolated Windows recorder and Remotion project](marketing/README.md). The Release app ran on a private desktop with synthetic input. Capture checked hold recognition and lasso selection. No physical tablet or desktop recording was involved.
- Reviewed the low-resolution cut and revised the framing. Check the local gallery in `artifacts/marketing/index.html` before publication. Partner Center validation remains outstanding.

# Phase 03.6 — Penartis technical identity

- Renamed the [repository](https://github.com/emrecan15/penartis), solution, projects, binaries and resources. The installer, startup registrations, session mutexes, profiles and development MSIX now use separate Penartis identities. No migration or removal of prior installations or data.
- Windows x64 Release built with zero warnings or errors. All 88 non-stress tests passed. Verified setup metadata, release checksums, portable and MSIX payloads, package identity and the original ICO. Installation, GUI and hardware checks remain unverified.

# Phase 03.5 — Penartis branding and accents

- Applied the supplied icon and package logos. Kept the installer ID, executable, repository, startup registrations, mutex names and profile locations stable. The Store display name is Penartis – Screen Pen.
- Soft Amber is the new default. Existing accents are retained. The inline picker shares the drawing palette and keeps UI edits separate from ink.
- Windows x64 Release built cleanly and all 88 non-stress tests passed. Offscreen WPF checks covered RGB validation, HEX synchronization and Apply across Light, Dark and System. Setup metadata, release checksums, MSIX contents and original logo bytes were verified.
- No installer upgrade, live shell icon checks, packaged launch, hardware testing or WACK in this phase. The Phase 03 signing and certification limitations still apply.

# Phase 03 — MSIX prototype

- [Build and installation](docs/MICROSOFT_STORE_READINESS.md) for the independent self-contained development MSIX. Windows x64 Release built with zero warnings/errors. All 87 non-stress tests passed, including synthetic storage and sign-in checks. MakeAppx and archive checks passed.
- Windows denied loose development registration (0x80073CFF). No packaged launch or runtime behavior was verified. Test a signed install on a configured device. Defer the manual matrix and WACK to Phase 05.

# Phase 02 — Microsoft Store readiness

- Completed the [source audit](docs/MICROSOFT_STORE_READINESS.md) and [privacy draft](docs/PRIVACY_POLICY.md). Windows x64 Release built cleanly and all 88 tests passed. No MSIX, WACK or physical device testing in this phase.
- Next, confirm Partner Center identity and prototype packaged startup and isolated storage. Verify coexistence with both existing editions before submission.

# Phase 01 — Voluntary support

- Added optional support in Settings → About, the README and GitHub funding metadata. No version or packaging changes.
- Windows x64 Release build passed with no warnings or errors. All 88 tests passed. A synthetic button click verified the destination without launching a browser. An offscreen WPF check verified English and Turkish labels, layout and theme brushes in Light, Dark and System modes.
- Manual keyboard and screen reader checks, actual browser launch and browser failure handling remain unverified.

# Penartis 1.0.1

Native input consumed mouse movement before WPF could update the cursor. Windows could still route the stationary cursor to the previous app until the transparent layer became interactive. Surfaces now answer client cursor requests and ask Windows to reassess the hit target on mode changes. The captured popup and test pad share the same selection. Imported handles are released on replacement and shutdown. Successful saves retain the current and backup imports.

- Release build clean, 87 tests passed. Run scripts/smoke.ps1 with -CheckCursor on a single primary display to verify Windows cursor handles using actual pointer movement. This moves the pointer and restores its position.
- On one Windows desktop, verified 16 consecutive stationary Pen activations, toolbar return, popup capture and dismissal, color and width changes, Default and Crosshair in the test pad, .ani and .cur imports, tool transitions, click-through, foreground focus and single-instance recovery. Confirmed the saved .ani selection across installed and portable launches and missing-file fallback. The original settings and backup were restored byte-for-byte.
- The matched 12-cycle smoke workload processed 852 messages with two peak strokes. Input mean/p95 measured 0.0370/0.0678 ms and rendering preparation 0.1049/0.4296 ms. Allocations were 21.47 MiB, private memory 186.7 MiB, working set 262.3 MiB and handles 1,909. These single-run measurements exclude input-to-display latency.
- Verified the Penartis 1.0.1 wizard and upgraded an existing 1.0.0 installation in place. One Windows uninstall entry showed Penartis, Emre Can and 1.0.1. Settings, backup, four QA cursor files and install location were unchanged. The portable build loaded its bundled runtime. Both packages are unsigned.
- Still check visible animation on hardware, physical tablet hover and pressure, mixed-DPI displays, sign-in launch and clean Windows machines without .NET. The extended memory workload remains above target.

## Penartis 1.0.0 · release candidate

All four planned phases implemented. Windows x64 self-contained installer and portable ZIP are unsigned. Phase 4 added rotated ellipse fitting, ink coverage for concave lassos, tapered stroke hits, dot pressure and release endpoint fixes, capture interruption handling, resume recovery, per-monitor popover positioning and a shared app/tray icon. Logs rotate at 1 MiB. History keeps original edits while detached visuals can be collected.

## Validation

Release build passed with zero warnings or errors. All 74 xUnit cases passed including the original 60. Verified checksum, extracted ZIP launch, per-user install, same-version upgrade, Start Menu entry, uninstall and preferences preservation. Both copies loaded their bundled runtime on a development PC.

Matched desktop smoke runs used 12 settings cycles and 845 input messages. The toolbar appeared after 684 / 690 ms before / after. Input mean and p95 were 0.0500 / 0.1087 ms before and 0.0409 / 0.0721 ms after. Render preparation mean and p95 were 0.1655 / 0.8116 ms before and 0.1507 / 0.5791 ms after. Allocations fell from 28.18 to 21.42 MiB. CPU time was 6.69 / 6.05 s, with 0 ms recorded in both three-second idle samples. Private memory was 184.2 / 184.5 MiB, working set 259.3 / 259.8 MiB and handles 1,909 / 1,913. Peak two strokes, zero at exit. These single-run figures exclude display latency.

- Six rounds each at 1,000, 3,000 and 10,000 mixed annotations exercised pressure, geometry, text, lasso transforms, erasing, history, boards and WPF bitmap rendering. The 10,000 item runs took 430–437 ms to flush and render a full scene and 283–341 ms for both transforms after warmup. Private memory varied from 236 to 323 MiB with 505 handles. The initial single-run transform comparison was 2,257 to 500 ms after replacing visuals in place.
- A separate 48-cycle UI check exercised themes, language, settings, presets, popovers and collapse. Handles held at 1,535. Only one closed window remained reachable at the final sample without forced collection. Private memory reached 174.4 MiB and finished at 168.8 MiB. Extended usage exceeds the 150 MiB target.
- Verified desktop hit targets, unchanged foreground, real Windows shortcut registration and conflict recovery, Ctrl+Z scope, synthetic drawing, laser expiry, text and capture cancellation. Inspected rendered English and Turkish controls in light and dark modes.

## Open checks

Test physical XP-Pen, Wacom and Huion pressure, hover and express keys, 144 Hz presentation, real mixed-DPI changes and monitor hotplug, sleep/resume, startup at sign-in, clipboard targets and clean Windows 10/11 machines without a development runtime. No signing or sustained frame-rate claim.
