# Packaged acceptance checks

Use a clean test account with a trusted test build or a Microsoft-signed private flight. Keep test credentials and trust changes off the production PC. Record OS build, package identity, hardware and results.

- [ ] Launch without admin rights, draw over a slide, highlight, hold to recognize a shape and move it with the lasso. Verify Spotlight, Ghost, Mouse Mode and pen restoration.
- [ ] Check the tray, toolbar recovery and shortcut conflicts. Launch twice, then try the other distribution. Confirm a single overlay. Exit and check that shortcuts are released.
- [ ] Start with Soft Amber. Save custom colors, Turkish settings and an imported cursor. Restart and check persistence, backup recovery, logs and isolation from the desktop profile.
- [ ] Verify startup is off. Enable it, sign out and in, then disable it. Check Windows-disabled behavior and cleanup on uninstall. Repeat through an update.
- [ ] Verify the About support URL, keyboard activation and browser failure feedback without completing a transaction. Test both languages and all themes.
- [ ] Capture each monitor, a region, all screens and transparent ink. Test PNG, cancel and clipboard. Check a secondary monitor left of the primary, 100% and 150% DPI, hot-plug and resume.
- [ ] Use a real Windows Ink tablet to check pressure, hover, eraser behavior, calibration and palm interaction. Verify physical alignment on both screens.
- [ ] Review keyboard-only use, Narrator and high contrast. Run the [Windows App Certification Kit](https://learn.microsoft.com/en-us/windows/uwp/debug-test-perf/windows-app-certification-kit) on the installed release-equivalent app. Save the XML and HTML reports and investigate failures.
- [ ] Verify test package uninstall removes its local state as expected and leaves exported PNGs and desktop settings intact.
