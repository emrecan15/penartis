# Penartis privacy policy

Effective 30 December 2026 · Penartis for Windows · Emre Can (Emre Can Software)

Penartis lets you draw over your Windows desktop, annotate a board and export images. You can use it offline without an account. Penartis processes your work on your device. It does not automatically send your drawings, screen contents, preferences or diagnostics to Emre Can. The app has no built-in advertising, analytics or remote crash reporting.

## Drawing and keyboard input

Penartis uses mouse and pen positions, timing, pointer identifiers and available pressure readings to draw strokes and show pen feedback. It processes text you enter for annotations. Boards, annotations and undo history stay in memory during your session. Exiting Penartis discards unsaved work. Hiding the toolbar can leave the session running.

Windows tells Penartis when a registered shortcut is pressed, including while another app has focus. Penartis also checks Shift while drawing shapes and accepts key combinations when you configure shortcuts. It does not keep a record of your typing in other applications.

## Screenshots and clipboard

When you choose a capture command or use an assigned shortcut, Penartis can capture all screens, the monitor containing the toolbar or a selected region. **Visible information from other apps and notifications may be included.** Capture occurs before the save dialog appears. Cancelling the dialog leaves no new PNG from that command. Transparent export renders your annotations without the desktop.

You can save a PNG to a location you choose or copy the image to the Windows clipboard. Text fields also support ordinary clipboard commands. Penartis does not monitor clipboard history. Other apps can access clipboard contents, and Windows may retain or sync them according to your settings. A shared or synchronized folder may make files available to others. Review images before sharing them.

## Settings, cursor files and diagnostics

The installer and portable editions share `%LOCALAPPDATA%\penartis` under your Windows account. The MSIX edition uses its own `%LOCALAPPDATA%\Packages\<package family>\LocalState\penartis` folder. It does not import your other editions' settings. In **Settings → About**, choose **Open log folder** to inspect the active folder.

- `settings.json` and its recovery copy `settings.json.bak` can contain language, theme, toolbar position, startup preferences, shortcuts, colors, pen settings and names you give presets. A temporary file is used during saves. Penartis reads the Windows theme preference in System mode.
- When you import a cursor, Penartis copies the selected file into `Cursors` under a generated name. It removes old managed copies during successful settings saves, keeping those referenced by current and backup settings. Your original file remains where you selected it.
- `penartis.log` records timestamps, rendering information, stroke and input counts, memory use, performance timings and errors for troubleshooting. Errors may include file paths, your Windows account name or other details from an exception. Optional performance profiling adds timing and allocation statistics. When the log reaches 1 MiB, the next write rotates it to `penartis.log.1`, replacing the previous copy.

These files rely on Windows account and file permissions. Penartis does not separately encrypt them. Anyone with access to the files may read them. Review logs before sharing them for support.

Launch at sign-in is optional. The installer and portable editions register the executable path in your Windows account's startup registry settings. The MSIX edition uses a separate Windows startup task. You can turn startup off in Penartis or manage the task in Windows Startup Apps, subject to your organization's policies.

## Websites and voluntary support

The About page opens [GitHub](https://github.com/emrecan15/penartis) or, where available, [Buy Me a Coffee](https://buymeacoffee.com/emrecan15) in your default browser only when you select the corresponding link. Penartis passes a fixed web address without attaching your work or settings. The site receives normal browser requests, which may include your IP address and cookies. Its own privacy practices apply to your visit and any information you submit. Support is optional. Penartis does not process payment details.

## Your choices and deletion

To remove local preferences, backups, imported copies and logs, disable launch at sign-in, choose **Exit** from the tray menu and delete the relevant Penartis data folder above. Deleting the shared folder resets both installer and portable editions. Removing either edition can leave that folder in place.

Normal MSIX updates within the same package family retain the package's local files. Windows normally removes those files on reset or uninstall. Back up anything you need first. Delete exported images outside the app folder, synchronized copies and clipboard history separately using Windows or the service you chose.

## Contact

For privacy questions or requests about your information, email [penartis.support@gmail.com](mailto:penartis.support@gmail.com). If you contact support, Emre Can receives your email address, message and any attachments through the email provider and uses them to respond. Send only what is needed. Remove personal details from screenshots and logs before sharing them. You can request access, correction or deletion of information you sent. Files stored only on your device remain under your control.
