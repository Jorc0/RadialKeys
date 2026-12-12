# Changelog

What changed in each release of RadialKeys, written for the people who use it. The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and versions follow [Semantic Versioning](https://semver.org/).

## [1.2.0] - 2026-12-12

Shift on a mouse button, asked for by one of the first people who tried RadialKeys. Nothing changes until you edit `buttons` in `settings.json`: every button keeps the job it had.

### Added

- **Shift and symbols on a button.** A mouse button can bring the upper case or the symbols page for a moment, the way Shift works. Hold it and the page stays until you let go. Press and release it and the page stays for the next key only, then the keyboard goes back by itself, so nothing has to be held while you aim. Pressing it again cancels. With Shift on a button, typing "Hello" no longer takes a trip to the upper case page and back.
- **Choose what each button does.** `buttons` in `settings.json` sets the job of the right click (point and click mode), the middle click, the two side buttons and the horizontal wheel: `shift`, `symbols`, any other page of the layout (such as `page:accents` in the Spanish one), Enter, Backspace, Space, the ← and → arrow keys, next or previous page, close, or nothing. See [Mouse buttons](https://github.com/Jorc0/RadialKeys/blob/v1.2.0/README.md#mouse-buttons).
- While a page is there for a moment, the dot of the page you will go back to shows as a hollow circle at the center of the ring.

### Changed

- Joystick mode: the bar under the ring names the buttons that type a space and Enter, following your `buttons`. If no button types Enter, it shows ↩ —.
- Translations: `stick.backspace`, `stick.space` and `stick.enter` now have `{0}` where the name of the button goes, and the button names are new texts (`button.…`). A translation of your own with the old full labels still loads, but those labels do not follow your `buttons`.

## [1.1.0] - 2026-12-10

A full review of the app before sending it to the Logitech Marketplace: input, start-up and shutdown, themes, translations, design and packaging.

### Added

- A notice in the tray when the keyboard cannot open because the focused window runs as administrator. Before, it opened and nothing you typed arrived.
- Theme files are checked more strictly, and each problem is reported with the name of the setting that is wrong: sizes out of range, an empty font name, a missing color.
- `--preview` reports a theme that does not load instead of drawing the default one in its place, and its images are twice as sharp.
- The package carries the license of RadialKeys and the notices of the bundled .NET runtime.
- This changelog.

### Changed

- Clicking the thin gaps between the text bar, the ring and the buttons no longer closes the keyboard. Only the area around it does, where the pointer turns into a red cross.
- The "Click to close" label has its own background and stays whole at the edges of the keyboard. It used to be cut off and hard to read over a bright window.
- The red of *Close* is lighter in the Default, Flat dark and High contrast themes, so its text is readable on the button, also while pointed at.
- The flat themes outline the button or group under the pointer. Before, only a slight change of shade showed it.
- In joystick mode the dot that follows the mouse stops short of the chosen group, so it no longer covers the little mouse icons that say which button types which key.
- High contrast theme: the keys of the chosen group no longer touch its outline.
- Joystick mode: the Enter button reads "M. click" (middle click, the click of the wheel) instead of "Wheel", which could be taken for scrolling.
- The Enter symbol is now ↩. The old one was a faint outline next to the other symbols.
- Spanish layout: the symbols page has `~` in place of `€`, which is already on the accents page.
- The text you typed is cleared from the bar when the keyboard closes.
- The page name sits centered in the middle of the ring, and the text cursor no longer touches the last letter.
- New icon with slices, like the keyboard itself since the Default theme uses them, simplified at the small sizes of the tray. The plugin icon keeps the margin the Marketplace asks for.
- The pointer of the Flat dark, Flat light and Futuristic themes has a color of its own (white, or dark on the light theme). It had the color of the key it was pointing at and disappeared over it.
- When Logi Options+ unloads or uninstalls the plugin, the keyboard app quits with it, so an update can replace its files.
- A theme is known by its file name. The `id` inside the file no longer has to match.

### Fixed

- The `Esc` key of the symbols page closed the keyboard instead of typing Escape.
- After locking the PC or answering an administrator prompt with the keyboard open, the next click could be lost.
- If Windows dropped the mouse hook, the keyboard opened but ignored the mouse until the app was restarted. It now takes a fresh hook each time it opens.
- If the keyboard could not take the mouse, it stayed on screen with no way to use it. It now closes and says why.
- A broken layout or theme in the settings folder hid the bundled one with the same name. The bundled one is used and the problem is reported.
- A theme that was selected but missing gave no warning.
- Changing a setting from the tray menu while `settings.json` was unreadable replaced it with defaults. A copy is kept as `settings.json.bak`.
- A power cut or crash while saving could leave `settings.json` half written.
- If the app failed to start, the plugin started it again every few seconds and the error kept coming back. It now waits for the next press of the button.
- Quitting the app from the tray menu, or ending it from Task Manager, is respected: the plugin no longer brings it back until you press its button again.
- `RadialKeys.exe --quit` and `--close` started the app when it was not running.
- An error in a tray menu action showed a crash window. It is written to the log instead.
- The app did not start when its log file could not be written.
- Long translations spilled out of the buttons and the text bar. They shrink to fit, and the four buttons keep one text size.
- A layout with an empty page, or with invisible control characters as a key, was accepted and failed later.

### Security

- A theme can only name an installed font. A path in `fontFamily` could make the app read a font from another PC on the network.
- Layout, theme and language names can no longer point outside their folders.
- The version of the Logitech SDK the plugin is built with is fixed, and the build service has read-only access to the repository.

## [1.0.1] - 2026-12-10

### Changed

- The package brings its own .NET runtime, so nothing else has to be installed. It grows to about 60 MB.
- The keyboard always opens whole: near a screen edge it moves inwards, and on a small or scaled screen it shrinks to fit. Each monitor's own scaling is used.

### Added

- The log records where on screen the keyboard opened, to help with reports from other setups.
- Forms on GitHub to send feedback or report a bug.

## [1.0.0] - 2026-12-04

First release.

### Added

- A radial keyboard that opens around the cursor and types into the focused window without taking the focus.
- Two ways to drive it: point and click with the keyboard's own pointer, or joystick, where you push the mouse towards a group and a button types each of its keys.
- Pages for lower case, upper case, numbers and symbols, and accents; English and Spanish layouts, and your own as JSON files.
- Delete, Space, Enter and Close buttons; hold Delete to keep deleting.
- Five themes (Default, Flat dark, Flat light, Futuristic and High contrast) and your own as JSON files.
- Haptic feedback on the Logitech MX Master 4 for each key, button and page change, through a plugin for Logi Options+.
- A global hotkey, a tray menu for the settings, and English and Spanish translations.

[1.2.0]: https://github.com/Jorc0/RadialKeys/compare/v1.1.0...v1.2.0
[1.1.0]: https://github.com/Jorc0/RadialKeys/compare/v1.0.1...v1.1.0
[1.0.1]: https://github.com/Jorc0/RadialKeys/compare/v1.0.0...v1.0.1
[1.0.0]: https://github.com/Jorc0/RadialKeys/releases/tag/v1.0.0
