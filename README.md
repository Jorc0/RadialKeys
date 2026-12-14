# RadialKeys

*[Leer en español](README.es.md)*

A radial on-screen keyboard you drive with the mouse alone, in the spirit of the "daisywheel" keyboards of game consoles. It types into the window that has focus, most games included, and never steals that focus. With a Logitech MX Master 4 every key, button and page change can be felt through the mouse's haptic motor.

> Version 1.2 for Windows 10/11 ([what changed](CHANGELOG.md)). **Tried it? Please [tell us how it went](https://github.com/Jorc0/RadialKeys/issues/new?template=feedback.yml)**, even in two lines: it is the only way to know if it works beyond one PC. Bugs go to [issues](https://github.com/Jorc0/RadialKeys/issues/new?template=bug.yml), questions and ideas to [discussions](https://github.com/Jorc0/RadialKeys/discussions).

## How it works

Press the hotkey (default `Ctrl+Alt+Shift+K`, ideally mapped to a mouse button in Logi Options+). The keyboard appears around the cursor. There are two ways to drive it; switch in the tray menu (*Control*) or with `control` in `settings.json`.

![Point and click (left) and joystick (right)](docs/images/modes.png)

**Point and click** (default). The keyboard has its own pointer: move the mouse to a key and click it, like any on-screen keyboard. Every point of the ring belongs to its nearest key, so targets are large and forgiving.

| Input | Does |
|---|---|
| Left click | presses what the pointer is on: a key, the center (next page) or a button |
| Delete / Space / Enter / Close buttons | what they say; hold Delete to keep deleting |
| Click outside the keyboard, right click or `Esc` | close |
| Wheel | previous / next page |

**Joystick.** The mouse works like an analog stick, as on game-console keyboards: push it toward a group of four and the button you press picks the key. Nothing has to be aimed at, so with practice it is fast and can be done without looking. The chosen group shows a small mouse next to each key with the part that types it lit up.

| Input | Group selected | Center |
|---|---|---|
| Left / right click | left / right key | space / Backspace (hold to keep deleting) |
| Wheel up / down | top / bottom key | previous / next page |
| `Esc` or the hotkey again | close | close |

In both modes:

| Input | Does |
|---|---|
| Back / forward side buttons | Backspace (hold to keep deleting) / space |
| Middle click | Enter (closes by default) |
| Horizontal wheel | ← / → |

These are the jobs the buttons come with. They, and right click in point and click mode, can be given other jobs, such as Shift or the symbols page: see [Mouse buttons](#mouse-buttons).

While the keyboard is open, the real cursor stays still and every mouse event is swallowed, so a game underneath does not react. Buttons held before opening are released normally, so nothing gets stuck.

Characters available on the active keyboard layout are sent as scan codes (understood by games that read raw keyboard input); anything else is sent as Unicode.

![Bundled themes](docs/images/themes.png)

Five themes come bundled (default, futuristic, flat light, flat dark, high contrast) and making your own takes one JSON file: see [docs/THEMES.md](docs/THEMES.md).

## Pieces

| Project | What it is |
|---|---|
| `src/RadialKeys.App` | The keyboard: WPF overlay, low-level mouse hook, input injection, tray icon, hotkey. Runs on its own. |
| `src/RadialKeysPlugin` | Logi Actions SDK plugin: starts the app, adds a "Radial keyboard" action for the Actions Ring and plays haptic events on the MX Master 4. |
| `src/RadialKeys.Core` | Layouts, themes, translations, keyboard geometry and hit-testing, settings and the pipe protocol. |
| `tests/RadialKeys.Core.Tests` | Unit tests for the core. |

The app and the plugin talk over a per-session named pipe (`RadialKeys-<session>`) with one UTF-8 line per message. The plugin only sends `toggle`, and `quit` when it is unloaded; `open` and `close` come from the command line, which can send all four. The app answers with `haptic <event>`.

## Install

Download `RadialKeys_<version>.lplug4` from [Releases](https://github.com/Jorc0/RadialKeys/releases) and double-click it: Logi Plugin Service installs it, and the plugin starts the keyboard. The package does not come from the Logi Marketplace, so the installer may warn about that. Assign the *Radial keyboard* action or the hotkey to a mouse button in Logi Options+. If the action does not appear there, restart Logi Plugin Service from the Options+ settings; if it still does not, turn developer mode on as described under [Build and run](#build-and-run). Requires Logi Options+ with Logi Plugin Service 6.4 or later; nothing else, the keyboard brings its own .NET runtime.

## Build and run

Requirements: Windows 10/11, the .NET 10 SDK, and Logi Options+ with Logi Plugin Service 6.4+ for the plugin.

```powershell
dotnet build RadialKeys.slnx
dotnet test RadialKeys.slnx
```

A Debug build links the plugin into Logi Plugin Service (`%LOCALAPPDATA%\Logi\LogiPluginService\Plugins\RadialKeysPlugin.link`) and asks it to reload; the plugin then starts the app. If Logi Plugin Service does not load it, turn developer mode on with `logiplugintool devmode set true`; [LogiPluginTool](https://logitech.github.io/actions-sdk-docs/csharp/plugin-development/introduction/) is installed with `dotnet tool install --global LogiPluginTool`. `scripts/dev.ps1 -Test` stops the running app, rebuilds and tests in one go.

Without Logi software, run `bin/app/Debug/RadialKeys.exe` directly; everything except haptics works.

`scripts/pack.ps1` builds the Release package into `artifacts/`: the app inside is self-contained, so users need no .NET runtime. `scripts/sandbox-test.ps1` then runs that build on a clean Windows inside Windows Sandbox (no .NET, no Logi software) and collects previews, a screenshot and the log in `artifacts/sandbox`.

Command line: `RadialKeys.exe --toggle | --open | --close | --quit` forwards the command to the running instance.

## Configuration

Settings, logs and your own layouts, themes and translations live in `%APPDATA%\RadialKeys` (or in `RADIALKEYS_HOME` if that variable is set). `settings.json` is created on first run:

| Key | Default | Meaning |
|---|---|---|
| `language` | `auto` | UI language (`auto` follows Windows). |
| `layout` | `auto` | Layout id (`auto` follows the UI language). |
| `hotkey` | `Ctrl+Alt+Shift+K` | Global hotkey; any WPF key name, e.g. `F13`. |
| `anchor` | `cursor` | `cursor` or `center` of the monitor. |
| `inputMode` | `auto` | `auto` (scan codes when possible) or `unicode`. |
| `theme` | `default` | Theme id (see [docs/THEMES.md](docs/THEMES.md)). |
| `control` | `pointer` | `pointer` (point and click) or `stick` (joystick). |
| `pointerSpeed` | `1.0` | Pointer speed relative to the normal cursor. |
| `travel` | `140` | Joystick: mouse travel, in pixels, to reach a group. |
| `deadzone` | `0.35` | Joystick: share of `travel` that still counts as the center. |
| `closeAfterEnter` | `true` | Close the keyboard after Enter. |
| `scale` | `1.0` | Size of the keyboard. |
| `buttons` | see [Mouse buttons](#mouse-buttons) | What each mouse button does. |

Use "Reload settings" in the tray menu after editing.

## Mouse buttons

Upper case (ABC) and numbers and symbols (123) are pages of the same keyboard. You turn to them with the wheel (in point and click mode, also by clicking the center), and they stay until you turn the page again. A button can bring a page for a moment instead, the way Shift does:

- **Hold** the button and the page stays until you let go: hold, type `H`, release.
- **Press and release** it and the page stays for the next key of the ring only, then the keyboard goes back by itself, so nothing has to be held while you aim. A space, Enter or a deletion in between does not use it up. Press the button again before typing to cancel.

![Shift pressed once: upper case for one key (left), then back to lower case by itself (right)](docs/images/shift.png)

The small dots at the center are the pages, and the filled one is the page on screen. While a page is there for a moment, the dot of the page you will go back to shows as a hollow circle.

No button does this out of the box, because every button already has a job. To change one, choose *Open settings folder* in the tray menu, open `settings.json` in Notepad, change that button in the `buttons` block, save, and choose *Reload settings*. If the file has no `buttons` block (an older version created it), add one before the last `}`, with a comma at the end of the line above it. Buttons you leave out keep their default. This example puts Shift on the back side button and the symbols on the forward one; the other four lines are the defaults:

```json
"buttons": {
  "right": "close",
  "middle": "enter",
  "back": "shift",
  "forward": "symbols",
  "wheelLeft": "left",
  "wheelRight": "right"
}
```

| Button | Default | On the mouse |
|---|---|---|
| `right` | `close` | Right click. Point and click mode only; in joystick mode it picks keys. |
| `middle` | `enter` | Middle click (pressing the wheel). |
| `back` | `backspace` | Back side button. |
| `forward` | `space` | Forward side button. |
| `wheelLeft` | `left` | Horizontal wheel to the left, or the wheel tilted left. |
| `wheelRight` | `right` | Horizontal wheel to the right, or the wheel tilted right. |

| Action | Does |
|---|---|
| `shift` | Brings upper case (ABC, the page called `upper`). On that page it brings lower case (abc), like Shift with Caps Lock on. |
| `symbols` | Brings the numbers and symbols (123, the page called `symbols`). On that page it brings lower case (abc). |
| `page:<id>` | Brings a page of the layout by its id: `lower`, `upper`, `symbols`, and `accents` in the Spanish layout, for example `page:accents`. In your own layouts, the `id` of the page. |
| `enter`, `backspace`, `space` | Presses Enter, Backspace or Space. `backspace` keeps deleting while the button is held. |
| `left`, `right` | Presses the ← or → arrow key. |
| `nextPage`, `previousPage` | Turns the page, like the wheel. |
| `close` | Closes the keyboard. |
| `none` | Nothing. |

Good to know:

- Left click and the wheel are the keyboard's own controls and cannot be changed. Neither can right click in joystick mode, where it picks keys and, at the center, deletes.
- The horizontal wheel has no release, so a page brought with it always lasts for one key, and pushing the wheel again does not cancel it.
- You can leave Enter or Space without a button. In point and click mode the *Enter* and *Space* buttons of the bar still type them. In joystick mode the bar only tells you which button does what: left click at the center still types a space, but if no button is set to `enter` there is no way to type Enter, and the bar shows ↩ —.
- If Logi Options+ or other mouse software gives a button another job, RadialKeys no longer receives it as that button and cannot use it. Set it back to its normal action in that software first.
- If an action is misspelled, a warning appears from the tray icon when the settings load, and until you fix it RadialKeys uses the default for every setting, not only the buttons. Fix the file before choosing anything in the tray menu: that saves the defaults over it, and your version is kept as `settings.json.bak`.
- Two mistakes give no warning: a button name that is not in the table above is ignored, and a `page:` that the layout does not have leaves the button doing nothing.

## Translating and adding layouts

Both are plain JSON, loaded at runtime; no rebuild needed. Drop a file in `layouts/` or `locales/` next to the executable, or in your settings folder to override a bundled one.

- **Translations** (`assets/locales/<culture>.json`): copy `en.json` and translate the values. Missing keys fall back to English; `es-AR` falls back to `es`, then `en`.
- **Layouts** (`assets/layouts/<id>.json`): a list of pages, each with exactly 8 petals (clockwise from the top) of up to 4 keys in the order *left, right, top, bottom* as drawn inside the petal. A key is literal text, `""` for nothing, or a key name in braces: `{Enter}`, `{Backspace}`, `{Tab}`, `{Escape}`, `{Space}`, `{Left}`, `{Right}`, `{Up}`, `{Down}`, `{Home}`, `{End}`, `{Delete}`. A page can be derived from an earlier one with `"from": "lower", "transform": "upper"`.

The plugin's own strings are translated with XLIFF files in `src/RadialKeysPlugin/package/localization` (see the [SDK localization guide](https://logitech.github.io/actions-sdk-docs/csharp/plugin-features/plugin-localization/)).

## Haptic events

| Event | When | Default waveform |
|---|---|---|
| `rk_open` | keyboard opens | damp state change |
| `rk_close` | keyboard closes | subtle collision |
| `rk_hover` | the pointer moves onto another key or button | subtle collision |
| `rk_type` | a character or key is sent | sharp state change |
| `rk_erase` | Backspace | damp collision |
| `rk_page` | page change | sharp collision |
| `rk_send` | Enter | completed |

Waveforms can be changed in `src/RadialKeysPlugin/package/events/extra/eventMapping.yaml`.

## Known limits

- Exclusive fullscreen hides any overlay; use borderless windowed mode.
- Windows does not let a normal process send input to an elevated one: when the focused window runs as administrator, RadialKeys shows a notice instead of opening. If the game runs as administrator, RadialKeys must too.
- Anti-cheat systems may treat injected input differently; check the rules of each game.

## Privacy

RadialKeys collects nothing and never connects to the network. While the keyboard is open it reads mouse input to drive it and sends the keys you choose to the focused window; none of that is recorded. It writes only its settings file and a local log (starts, settings, where on screen the keyboard opened, errors; never typed text), both in the settings folder. The bundled .NET runtime also unpacks its native libraries to the temp folder on first run.

## Support

RadialKeys is free and will stay free. If it is useful to you, you can buy me a coffee on [Ko-fi](https://ko-fi.com/jorc0) or [Buy Me a Coffee](https://buymeacoffee.com/jorc0).

## License

[MIT](LICENSE)
