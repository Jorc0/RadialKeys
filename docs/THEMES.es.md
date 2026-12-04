# Crear temas

*[Read in English](THEMES.md)*

![Temas incluidos](images/themes.png)

Un tema es un archivo JSON. RadialKeys carga todos los `*.json` de dos carpetas; si las dos tienen el mismo id, gana la primera:

1. `themes/` dentro de tu carpeta de ajustes (`%APPDATA%\RadialKeys`, o `RADIALKEYS_HOME`): tus temas.
2. `themes/` junto a `RadialKeys.exe`: los que vienen incluidos ([`assets/themes`](../assets/themes) en este repositorio).

El tema se elige en el icono de la bandeja (*Tema*) o con `"theme": "<id>"` en `settings.json`.

## En cinco pasos

1. Copia [`assets/themes/default.json`](../assets/themes/default.json) a `%APPDATA%\RadialKeys\themes\mi-tema.json`.
2. Cambia `id` a `mi-tema` y `name` por el nombre que quieras ver en el menú.
3. Edita colores y tamaños. Solo hace falta lo que cambies: lo que falte se queda como en el tema por defecto.
4. Míralo sin abrir el teclado:

   ```powershell
   RadialKeys.exe --preview mi-tema vista.png
   RadialKeys.exe --preview C:\ruta\a\mi-tema.json vista.png
   RadialKeys.exe --preview mi-tema vista.png en    # textos y distribución en otro idioma
   RadialKeys.exe --preview mi-tema vista.png es stick    # modo joystick
   ```

5. Elígelo en el menú de la bandeja (usa *Recargar ajustes* si todavía no aparece).

Si un tema tiene un error, RadialKeys avisa con una notificación de qué y dónde, y vuelve al tema por defecto.

## Referencia

| Propiedad | Por defecto | Qué es |
|---|---|---|
| `id` | — | Obligatorio. Único; por costumbre, igual que el nombre del archivo. |
| `name` | `Default` | Lo que sale en el menú. Los temas incluidos se traducen con las claves `theme.<id>` de `assets/locales`. |
| `shape` | `segments` | `segments` (ocho porciones de anillo) o `petals` (ocho círculos separados). |
| `fontFamily` | `Segoe UI` | Cualquier fuente instalada. Admite una lista de reserva separada por comas: `"Bahnschrift, Segoe UI"`. |
| `fontWeight` | `SemiBold` | `Thin`, `Light`, `Normal`, `Medium`, `SemiBold`, `Bold`, `ExtraBold`, `Black`. |
| `fontSize` | `20` | Tamaño de las teclas. |
| `hoverFontSize` | `28` | Tamaño de la tecla bajo el puntero. |
| `borderWidth` | `1` | Contorno de paneles, disco y pétalos; `0` para un aspecto plano. |
| `hoverBorderWidth` | `3` | Contorno de lo que está bajo el puntero. |
| `cornerRadius` | `14` | Redondeo de la barra de texto y de los botones. |
| `pointerRadius` | `9` | Tamaño del anillo del puntero. |
| `glow` | ninguno | Opcional, `{ "color": "#FF00E5FF", "radius": 14 }`: un halo suave alrededor de todo. |

### Colores

Los colores van como `#RRGGBB` o `#AARRGGBB` (`AA` es la opacidad: `00` transparente, `FF` opaco).

| Color | Dónde se usa |
|---|---|
| `backdrop` | Zona alrededor del teclado; transparente por defecto. Con un valor translúcido oscurece lo de detrás. |
| `panel`, `panelBorder` | Barra de texto de arriba. |
| `text` | Texto escrito. |
| `muted` | Pista que sale mientras no hay nada escrito, puntos de las páginas no activas. |
| `disc`, `discBorder` | El círculo grande. |
| `petal`, `petalBorder` | Cada grupo de cuatro teclas. |
| `petalHover` | El grupo bajo el puntero (también el centro cuando está encima). |
| `key` | Letras de las teclas, y el contorno de los ratoncitos del modo joystick. |
| `keyHover`, `keyHoverBackground` | Letra y círculo de la tecla bajo el puntero. |
| `hub`, `hubText` | Botón central que cambia de página. |
| `accent` | Contorno de lo que está bajo el puntero, punto de la página actual, la parte encendida de los ratoncitos y el punto del joystick. |
| `button`, `buttonHover`, `buttonText` | Botones Borrar, Espacio, Intro y Cerrar. |
| `close` | Texto del botón Cerrar, y el puntero cuando está fuera (un clic cierra). |
| `pointer`, `pointerBorder` | Anillo del puntero y su contorno. |

## Accesibilidad

- El texto debería tener un contraste de al menos 4,5:1 con su fondo (WCAG AA); `high-contrast` va muy por encima.
- Que `keyHover` se distinga mucho de `key`, y `keyHoverBackground` de `petalHover`: así se ve dónde está el puntero.
- `fontSize`, `hoverFontSize` y `pointerRadius` grandes ayudan con poca visión; además, todo el teclado se agranda con `scale` en `settings.json`.
- No confíes solo en el color: `hoverBorderWidth` añade un contorno a lo que está bajo el puntero.

## Compartir un tema

Abre un pull request que añada tu archivo a `assets/themes/` y una entrada `theme.<id>` en cada archivo de `assets/locales/` (el nombre en inglés en `en.json`; los demás idiomas pueden copiarlo hasta que alguien lo traduzca). Las pruebas comprueban que todos los temas incluidos se cargan.
