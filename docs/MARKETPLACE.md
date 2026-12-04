# Logitech Marketplace submission

Texts for the form at https://marketplace.logi.com/contribute (plain text, English, no links, per the [approval guidelines](https://logitech.github.io/actions-sdk-docs/plugin-approval-guidelines/)).

## Package

```powershell
scripts/pack.ps1    # Release build, tests, pack and verify; the app inside is self-contained
```

## Name

RadialKeys

## Short description (max. 120 characters)

On-screen radial keyboard you type with using only the mouse, in any app or game, with haptic feedback on MX Master 4.

## Long description (max. 500 characters)

RadialKeys is an on-screen keyboard driven by the mouse alone, for anyone who cannot or does not want to reach for a keyboard, from accessibility needs to chatting in games. Open it from a mouse button or the Actions Ring and type by pointing at keys or by using the mouse like a joystick. It types into the focused window without stealing focus. Themes and layouts are plain files. MX Master 4 users feel every key. Windows only, nothing else to install. Collects no data.

## Disclosures for the reviewer

- No prerequisites besides the Logi Plugin Service: the helper is a self-contained .NET 10 executable, which is why the package is about 60 MB.
- The plugin starts a bundled helper, RadialKeys.exe (open source, same repository), which draws the keyboard. While the keyboard is open it uses a low-level mouse hook to read mouse input and SendInput to type the chosen keys into the focused window. It needs no elevation.
- No network access and no data collection. A local log stores starts, settings and errors, never typed text.
- License: MIT (serves as the end user license). Source: https://github.com/Jorc0/RadialKeys
