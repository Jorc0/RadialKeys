# Logitech Marketplace submission

Texts for the form at https://marketplace.logi.com/contribute (plain text, English, no links, per the [approval guidelines](https://logitech.github.io/actions-sdk-docs/plugin-approval-guidelines/)).

## Package

```powershell
scripts/pack.ps1    # Release build, tests, pack and verify; the app inside is self-contained
```

## Name

RadialKeys

## Short description (max. 120 characters)

On-screen radial keyboard driven by the mouse alone, in most apps and games, with haptic feedback on MX Master 4.

## Long description (max. 500 characters)

RadialKeys is an on-screen keyboard driven by the mouse alone, for anyone who cannot or does not want to reach for a keyboard, from accessibility needs to chatting in games. Open it from a mouse button or the Actions Ring and type by pointing at keys or by using the mouse like a joystick. It types into the focused window without stealing focus. Themes and layouts are plain files. MX Master 4 users feel every key. Windows only, nothing else to install. Collects no data.

## Release notes (max. 1000 characters)

First release on the Logi Marketplace.

- Type with the mouse alone: point at a key and click, or use the mouse like a joystick.
- Opens from a mouse button, the Actions Ring or a hotkey, and types into the focused window without stealing focus.
- Haptic feedback on the MX Master 4 while you type.
- Five themes, one of them high contrast, and English and Spanish layouts. Themes, layouts and translations are plain files you can edit.
- Shows a notice instead of opening over a window that runs as administrator, where Windows does not let it type.
- Nothing else to install: the keyboard brings its own runtime.

## Disclosures for the reviewer

- It is not a keylogger. It installs no keyboard hook and never reads keystrokes. It reads the mouse, through a low-level mouse hook, only while the keyboard is open, and uses SendInput to type the chosen keys into the focused window.
- The plugin starts a bundled helper, RadialKeys.exe (open source, same repository), which draws the keyboard. The helper is started when Logi Plugin Service loads the plugin and runs in the background with a tray icon. The plugin asks it to quit when the plugin is unloaded or uninstalled. It needs no elevation.
- It registers one system-wide hotkey (default Ctrl+Alt+Shift+K, configurable) and, only while the keyboard is open, Esc to close it.
- No prerequisites besides the Logi Plugin Service: the helper is a self-contained .NET 10 executable, which is why the package is about 60 MB. On first run the single-file runtime unpacks its native libraries to %TEMP%\.net\RadialKeys.
- No network access and no data collection. Files written: %APPDATA%\RadialKeys\settings.json and the log %APPDATA%\RadialKeys\logs\radialkeys.log, which stores starts, settings, where on screen the keyboard opened and errors, never typed text.
- Known limits a tester will hit: it cannot type into elevated (administrator) windows and shows a notice instead of opening over them, and exclusive-fullscreen games hide the overlay (borderless or windowed mode works).
- License: MIT (serves as the end user license). Source: https://github.com/Jorc0/RadialKeys
