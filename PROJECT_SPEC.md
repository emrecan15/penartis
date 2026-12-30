# Penartis product and architecture

Penartis is a native Windows 10/11 x64 desktop annotation app for daily handwriting, teaching and presentations. Preserve handwriting detail, avoid focus changes, keep controls accessible and let users return to their desktop immediately.

## Architecture

- Penartis uses the reserved Store display name **Penartis – Screen Pen**. The installer and portable app run `penartis.exe` with a shared per-user profile. MSIX uses separate package storage and a Windows startup task. No migration from earlier product identities is performed.
- Appearance supports Light, Dark and System themes. New profiles use Soft Amber. Presets and custom HEX, RGB and HSV edits affect only the interface.

- App owns the session mutex, display lifecycle, shortcut registrations and shutdown. Toolbar binds to Tools. Preferences and diagnostics stay in Local AppData.
- Each monitor has a nonactivating Per-Monitor V2 layered window. Mouse Mode applies WS_EX_TRANSPARENT and keeps ink visible. A separate tool window stays interactive.
- PointerInput uses WM_POINTER pen history for device identity, pressure and chronological samples. This gives direct control of batching and capture without running WPF stylus promotion alongside it. Standard mouse messages provide pressureless input. Drivers need Windows Ink for pressure.
- Workspace keeps one Document per board. Ordered replacements group edits by gesture. A spatial grid filters candidates for swept erasing and lasso selection. Temporary marks expire outside history. Stroke retains physical desktop samples and style snapshots. A bounded filter produces variable-radius nodes. CanvasHost maps pixels to DIPs, redraws a short active tail and caches frozen geometry in completed visuals. Apply opacity once per stroke. Screen captures use physical pixel bounds. Ink export renders a clean WPF scene without controls or board backgrounds.
- Shared WPF control templates and theme resources style the toolbar, popovers and settings. English labels key the Turkish resource map. The test pad reuses PointerInput, Document and CanvasHost.
- Pen cursors use the same selection on the test pad and every drawing surface. Handle native cursor requests locally. Mouse Mode leaves cursor ownership with the underlying app.
- The notification icon can recover the toolbar. Shortcut recording probes Windows before changing stored bindings. Startup is opt-in for the current Windows user. Preferences use an atomic JSON replacement and one backup.
- Target 144 Hz (6.94 ms per frame), under 1% idle CPU and about 150 MB or less idle private memory. Profile real presentation and resource use before considering a native renderer.
- Settings → About offers voluntary support through Buy Me a Coffee. Only an explicit button activation opens the default browser. All features remain free.

## Marketing

The [capture and trailer project](marketing/README.md) runs separately from the solution and release workflows. It uses the Release app on a private desktop with synthetic slides. Raw captures and Store assets stay local. The [project website](https://emrecan15.github.io/penartis/) hosts the approved web media and bilingual privacy policy.

## Distribution

The [production MSIX](docs/MICROSOFT_STORE_READINESS.md) uses Partner Center identity, an opt-in startup task and the approved external support button. Keep Store packaging separate from GitHub distribution. For a new stable GitHub release, update the version and release notes, then run Windows distribution on main with publication enabled. The workflow checks a fresh installation and rejects existing tags and releases. A normal manual run or tag push only builds and checks artifacts.

## Roadmap

1. Foundation and professional ink. Desktop overlay, input, pen, highlighter, basic stroke eraser, history, visibility, vertical toolbar, essential shortcuts and CI.
2. Complete drawing tools. Marker, point and stroke erasers, lasso transforms, lines, arrows, rectangles, circles, ellipses, triangles, hold-to-shape, text, boards, fading ink, spotlight, ghost mode, screenshots and PNG export.
3. Premium UI and customization. Collapsible toolbar orientations, themes, tool presets, color controls, customizable shortcuts and tablet keyboard mappings, tray, startup options and English/Turkish localization.
4. Optimization, testing and release. Stress, leak, mixed-DPI and tablet validation, performance tuning, installer and portable distribution.
