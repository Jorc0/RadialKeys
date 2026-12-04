# Creating themes

*[Leer en español](THEMES.es.md)*

![Bundled themes](images/themes.png)

A theme is one JSON file. RadialKeys loads every `*.json` in two folders, the first one winning when both have the same id:

1. `themes/` inside your settings folder (`%APPDATA%\RadialKeys`, or `RADIALKEYS_HOME`): your own themes.
2. `themes/` next to `RadialKeys.exe`: the bundled ones ([`assets/themes`](../assets/themes) in this repository).

Pick a theme from the tray icon (*Theme*) or with `"theme": "<id>"` in `settings.json`.

## Quick start

1. Copy [`assets/themes/default.json`](../assets/themes/default.json) to `%APPDATA%\RadialKeys\themes\my-theme.json`.
2. Change `id` to `my-theme` and `name` to whatever the menu should show.
3. Edit colors and sizes. Only the values you change are needed: anything missing keeps the default.
4. Preview it without opening the keyboard:

   ```powershell
   RadialKeys.exe --preview my-theme preview.png
   RadialKeys.exe --preview C:\path\to\my-theme.json preview.png
   RadialKeys.exe --preview my-theme preview.png es    # labels and layout in another language
   RadialKeys.exe --preview my-theme preview.png en stick    # joystick mode
   ```

5. Choose it from the tray menu (use *Reload settings* if it is not listed yet).

If a theme has an error, RadialKeys tells you what and where in a notification and falls back to the default theme.

## Reference

| Property | Default | Meaning |
|---|---|---|
| `id` | — | Required. Unique, matches the file name by convention. |
| `name` | `Default` | Shown in the menu. Bundled themes are translated through `theme.<id>` keys in `assets/locales`. |
| `shape` | `segments` | `segments` (eight ring slices) or `petals` (eight separate circles). |
| `fontFamily` | `Segoe UI` | Any installed font. A comma-separated list works as fallback: `"Bahnschrift, Segoe UI"`. |
| `fontWeight` | `SemiBold` | `Thin`, `Light`, `Normal`, `Medium`, `SemiBold`, `Bold`, `ExtraBold`, `Black`. |
| `fontSize` | `20` | Size of the keys. |
| `hoverFontSize` | `28` | Size of the key under the pointer. |
| `borderWidth` | `1` | Outline of panels, disc and petals; `0` for a flat look. |
| `hoverBorderWidth` | `3` | Outline of whatever is under the pointer. |
| `cornerRadius` | `14` | Rounding of the text bar and the buttons. |
| `pointerRadius` | `9` | Size of the pointer ring. |
| `glow` | none | Optional `{ "color": "#FF00E5FF", "radius": 14 }`: a soft halo around everything. |

### Colors

Colors are `#RRGGBB` or `#AARRGGBB` (`AA` is opacity: `00` transparent, `FF` solid).

| Color | Used for |
|---|---|
| `backdrop` | Area around the keyboard; transparent by default. A translucent value dims the screen behind it. |
| `panel`, `panelBorder` | Text bar at the top. |
| `text` | Typed text. |
| `muted` | Hint shown while nothing is typed, inactive page dots. |
| `disc`, `discBorder` | The big circle. |
| `petal`, `petalBorder` | Each group of four keys. |
| `petalHover` | The group under the pointer (also the center when hovered). |
| `key` | Key labels, and the outline of the small mice shown in joystick mode. |
| `keyHover`, `keyHoverBackground` | Label and circle of the key under the pointer. |
| `hub`, `hubText` | Center button that switches pages. |
| `accent` | Outline of the hovered item, current page dot, the lit part of the small mice and the joystick dot. |
| `button`, `buttonHover`, `buttonText` | Delete, Space, Enter and Close buttons. |
| `close` | Close button text, and the pointer when it is outside (click closes). |
| `pointer`, `pointerBorder` | Pointer ring and its outline. |

## Accessibility checklist

- Text against its background should reach a contrast ratio of at least 4.5:1 (WCAG AA); `high-contrast` aims far higher.
- Keep `keyHover` very different from `key`, and `keyHoverBackground` from `petalHover`: that is how people see where they are.
- Bigger `fontSize`, `hoverFontSize` and `pointerRadius` help low vision; the whole keyboard can also be enlarged with `scale` in `settings.json`.
- Do not rely on color alone: `hoverBorderWidth` adds an outline to what is hovered.

## Sharing a theme

Open a pull request adding your file to `assets/themes/`, plus a `theme.<id>` entry in every file of `assets/locales/` (English name in `en.json`; other languages may copy it until someone translates it). Tests check that every bundled theme loads.
