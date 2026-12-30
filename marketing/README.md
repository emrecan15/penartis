# Penartis trailer and stills

Use Windows x64 with an interactive desktop, PowerShell 7.4+, the .NET 10 SDK, Node 24 with npm and local Chrome. Close Penartis before recording. The scripts use the [Remotion free license](https://www.remotion.dev/license) for individual use. The production app and CI do not depend on this directory.

Run from the repository root in PowerShell. Each stage replaces its own outputs.

```powershell
Set-Location marketing
npm.cmd ci --ignore-scripts --no-audit --no-fund
./capture.ps1
npm.cmd run check
./render.ps1 Preview
# Review ../artifacts/marketing/preview.mp4 before rendering the master.
./render.ps1 Master
./render.ps1 Posters
./render.ps1 Store
node verify.mjs
```

Use `-Chrome` for a different executable path and `-Workers` to adjust parallelism. After a full capture, `./capture.ps1 -Scenes style` refreshes just the personalization take. Use `npm.cmd run studio` to inspect the timeline.

## Capture

The recorder starts the Release assembly on a private Windows desktop. It uses the app's profiling mode for fresh preferences without loading or saving the normal profile. Normal diagnostic logging can still occur. It never switches the visible desktop or reads desktop pixels.

Scripted input feeds the running app's drawing pipeline, commands and WPF controls. The recorder checks the hold timer's recognized shapes and the lasso selection. It samples the real canvas, toolbar, menus and settings into a fixed 1920 × 1080 composition over synthetic slides or the app's boards. Frames advance at 60 samples per second with repeated frames for holds. Transient ink ages follow the edit timeline. This demonstrates the UI without measuring input latency or hardware behavior. Changes to internal method names or English controls can require recorder updates.

## Local outputs

Open `../artifacts/marketing/index.html` after validation. The gallery links to the 48-second silent master, Store encode, thumbnail, eight uncaptioned captures in `store/`, matching compositions in `posters/`, five lossless RGB takes in `originals/` and five 8-second MP4/WebM pairs in `clips/`. Use a player with H.264 RGB support for the originals. The preview is a separate review cut. PNG frames in `public/` and the generated timeline in `src/takes.json` are local intermediates.

The Store encode targets 50 Mbps H.264 High with a closed 30-frame GOP and silent 48 kHz stereo AAC-LC. AAC may use fewer bits for silence. Check the [Microsoft Store image and trailer guidance](https://learn.microsoft.com/en-us/windows/apps/publish/publish-your-app/screenshots-and-images) and validate in Partner Center before publication. Local checks cover media metadata and dimensions only.
