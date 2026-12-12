# Creating themes

*[Leer en español](THEMES.es.md)*

![Bundled themes](images/themes.png)

A theme is one JSON file, known by its file name: `my-theme.json` is the theme `my-theme`. RadialKeys loads every `*.json` in two folders, the first one winning when both have a file of the same name:

1. `themes/` inside your settings folder (`%APPDATA%\RadialKeys`, or `RADIALKEYS_HOME`): your own themes.
2. `themes/` next to `RadialKeys.exe`: the bundled ones ([`assets/themes`](../assets/themes) in this repository).

Pick a theme from the tray icon (*Theme*) or with `"theme": "<file name>"` in `settings.json`.

## Quick start

1. Copy [`assets/themes/default.json`](../assets/themes/default.json) to `%APPDATA%\RadialKeys\themes\my-theme.json`.
2. Change `id` to `my-theme`, like the file, and `name` to whatever the menu should show.
3. Edit colors and sizes. Only the values you change are needed: anything missing keeps the default.
4. Preview it without opening the keyboard:

   ```powershell
   RadialKeys.exe --preview my-theme preview.png
   RadialKeys.exe --preview C:\path\to\my-theme.json preview.png
   RadialKeys.exe --preview my-theme preview.png es    # labels and layout in another language
   RadialKeys.exe --preview my-theme preview.png en stick    # joystick mode
   ```

5. Choose it from the tray menu (use *Reload settings* if it is not listed yet).

If a theme has an error, RadialKeys tells you what and where in a notification and falls back to the default theme; `--preview` prints the error instead of drawing. A broken copy of a bundled theme in your folder falls back to the bundled one.

## Reference

| Property | Default | Meaning |
|---|---|---|
| `id` | — | Required. Use the file name: that is what the menu and `settings.json` go by. |
| `name` | `Default` | Shown in the menu. Bundled themes are translated through `theme.<id>` keys in `assets/locales`. |
| `shape` | `segments` | `segments` (eight ring slices) or `petals` (eight separate circles). |
| `fontFamily` | `Segoe UI` | Name of an installed font. A comma-separated list works as fallback: `"Bahnschrift, Segoe UI"`. Font files and paths are not accepted. |
| `fontWeight` | `SemiBold` | `Thin`, `Light`, `Normal`, `Medium`, `SemiBold`, `Bold`, `ExtraBold`, `Black`. |
| `fontSize` | `20` | Size of the keys, 1 to 200. |
| `hoverFontSize` | `28` | Size of the key under the pointer, 1 to 200. |
| `borderWidth` | `1` | Outline of panels, disc and petals; `0` for a flat look. Up to 100, like the three below. |
| `hoverBorderWidth` | `3` | Outline of whatever is under the pointer. Keep it visible: on the bottom buttons it is the clearest sign of what a click will do. |
| `cornerRadius` | `14` | Rounding of the text bar and the buttons. |
| `pointerRadius` | `9` | Size of the pointer ring, from 1. |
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
| `accent` | Outline of the hovered item, current page dot, the circle around the dot of the page to go back to, the lit part of the small mice and the joystick dot. |
| `button`, `buttonHover`, `buttonText` | Delete, Space, Enter and Close buttons. |
| `close` | Close button text, and the pointer when it is outside (click closes). |
| `pointer`, `pointerBorder` | Pointer ring and its outline. Choose colors different from `keyHoverBackground`: the pointer sits on that circle whenever it is on a key. |

## Accessibility checklist

- Text against its background should reach a contrast ratio of at least 4.5:1 (WCAG AA); `high-contrast` aims far higher.
- Keep `keyHover` very different from `key`, and `keyHoverBackground` from `petalHover`: that is how people see where they are.
- Give `pointer` a color of its own, with a `pointerBorder` that contrasts with it (white on dark, or dark on white, works on any theme). A pointer in the accent color disappears over the key it is pointing at.
- Bigger `fontSize`, `hoverFontSize` and `pointerRadius` help low vision; the whole keyboard can also be enlarged with `scale` in `settings.json`.
- Do not rely on color alone: `hoverBorderWidth` adds an outline to what is hovered.

## Sharing a theme

Open a pull request adding your file to `assets/themes/`, plus a `theme.<id>` entry in every file of `assets/locales/` (English name in `en.json`; other languages may copy it until someone translates it). Tests check that every bundled theme loads.
