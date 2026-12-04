# RadialKeys

*[Read in English](README.md)*

Un teclado en pantalla radial que se maneja solo con el ratón, como los teclados en «margarita» de las consolas. Escribe en la ventana que tenga el foco, juegos incluidos, y nunca le quita ese foco. Con un Logitech MX Master 4, cada pétalo, tecla y cambio de página se nota en el motor háptico del ratón.

> Estado: prototipo (0.1). Funciona en local en Windows; todavía tiene asperezas.

## Cómo se usa

Pulsa el atajo (por defecto `Ctrl+Alt+Shift+K`; lo ideal es asignarlo a un botón del ratón en Logi Options+). Aparece un anillo de ocho pétalos alrededor del cursor, que se queda quieto. Mueve el ratón hacia un pétalo para elegirlo y luego:

| Entrada | Con un pétalo elegido | En el centro (sin pétalo) |
|---|---|---|
| Clic izquierdo | carácter de la izquierda | espacio |
| Clic derecho | carácter de la derecha | cerrar |
| Rueda arriba / abajo | carácter de arriba / abajo | página anterior / siguiente |
| Botón lateral atrás | Retroceso | Retroceso |
| Botón lateral adelante | espacio | espacio |
| Clic central | Intro (cierra, por defecto) | Intro |
| Rueda horizontal | ← / → | ← / → |

Mientras el anillo está abierto, se tragan todos los eventos del ratón para que el juego de debajo no reaccione. Los botones que ya estaban pulsados al abrirlo se sueltan con normalidad: no se queda nada enganchado.

Los caracteres que existen en la distribución de teclado activa se mandan como códigos de escaneo (los entienden los juegos que leen el teclado en bruto); el resto, como Unicode.

## Piezas

| Proyecto | Qué es |
|---|---|
| `src/RadialKeys.App` | El teclado: ventana superpuesta WPF, gancho de ratón de bajo nivel, envío de teclas, icono de bandeja y atajo. Funciona por sí solo. |
| `src/RadialKeysPlugin` | Plugin del Logi Actions SDK: arranca la app, añade la acción «Teclado radial» para el Actions Ring y reproduce los eventos hápticos en el MX Master 4. |
| `src/RadialKeys.Core` | Distribuciones, traducciones, cálculo de la selección radial, ajustes y protocolo de la tubería. |
| `tests/RadialKeys.Core.Tests` | Pruebas unitarias del núcleo. |

La app y el plugin hablan por una tubería con nombre por sesión (`RadialKeys-<sesión>`), una línea UTF-8 por mensaje: el plugin manda `toggle`, `open`, `close` o `quit`; la app contesta con `haptic <evento>`.

## Compilar y ejecutar

Requisitos: Windows 10/11, el SDK de .NET 10 y, para el plugin, Logi Options+ con Logi Plugin Service 6.4 o posterior.

```powershell
dotnet build RadialKeys.slnx
dotnet test RadialKeys.slnx
```

La compilación Debug enlaza el plugin en Logi Plugin Service (`%LOCALAPPDATA%\Logi\LogiPluginService\Plugins\RadialKeysPlugin.link`) y le pide que lo recargue; el plugin arranca la app. Los plugins sin firmar solo se cargan con el modo desarrollador activado: `logiplugintool devmode set true` ([LogiPluginTool](https://logitech.github.io/actions-sdk-docs/csharp/plugin-development/introduction/)). `scripts/dev.ps1 -Test` cierra la app, recompila y pasa las pruebas de una vez.

Sin software de Logitech, ejecuta directamente `bin/app/Debug/RadialKeys.exe`: funciona todo menos la vibración.

Línea de comandos: `RadialKeys.exe --toggle | --open | --close | --quit` pasa la orden a la instancia que ya está en marcha.

## Ajustes

Los ajustes, los registros y tus propias distribuciones y traducciones están en `%APPDATA%\RadialKeys` (o en `RADIALKEYS_HOME`, si existe esa variable). `settings.json` se crea la primera vez:

| Clave | Por defecto | Qué hace |
|---|---|---|
| `language` | `auto` | Idioma de la interfaz (`auto` sigue a Windows). |
| `layout` | `auto` | Distribución (`auto` sigue al idioma). |
| `hotkey` | `Ctrl+Alt+Shift+K` | Atajo global; cualquier nombre de tecla de WPF, p. ej. `F13`. |
| `anchor` | `cursor` | `cursor` o `center` (centro del monitor). |
| `inputMode` | `auto` | `auto` (códigos de escaneo cuando se puede) o `unicode`. |
| `travel` | `140` | Recorrido del ratón, en píxeles, para llegar al pétalo. |
| `deadzone` | `0.35` | Parte de `travel` que todavía cuenta como centro. |
| `closeAfterEnter` | `true` | Cerrar el anillo tras pulsar Intro. |
| `scale` | `1.0` | Tamaño del anillo. |

Tras editarlos, usa «Recargar ajustes» en el menú de la bandeja.

## Traducir y añadir distribuciones

Las dos cosas son JSON que se cargan al arrancar, sin recompilar. Deja el archivo en `layouts/` o `locales/` junto al ejecutable, o en tu carpeta de ajustes para sustituir uno de los que vienen.

- **Traducciones** (`assets/locales/<cultura>.json`): copia `en.json` y traduce los valores. Las claves que falten salen en inglés; `es-AR` cae en `es` y luego en `en`.
- **Distribuciones** (`assets/layouts/<id>.json`): una lista de páginas, cada una con 8 pétalos exactos (en el sentido de las agujas del reloj desde arriba) de hasta 4 entradas en el orden *clic izquierdo, clic derecho, rueda arriba, rueda abajo*. Una entrada es texto literal, `""` para nada, o el nombre de una tecla entre llaves: `{Enter}`, `{Backspace}`, `{Tab}`, `{Escape}`, `{Space}`, `{Left}`, `{Right}`, `{Up}`, `{Down}`, `{Home}`, `{End}`, `{Delete}`. Una página puede derivarse de otra anterior con `"from": "lower", "transform": "upper"`.

Los textos del propio plugin se traducen con archivos XLIFF en `src/RadialKeysPlugin/package/localization` (ver la [guía de localización del SDK](https://logitech.github.io/actions-sdk-docs/csharp/plugin-features/plugin-localization/)).

## Eventos hápticos

| Evento | Cuándo | Vibración por defecto |
|---|---|---|
| `rk_open` | se abre el anillo | damp state change |
| `rk_close` | se cierra | subtle collision |
| `rk_hover` | se elige otro pétalo | subtle collision |
| `rk_type` | se manda un carácter o tecla | sharp state change |
| `rk_erase` | Retroceso | damp collision |
| `rk_page` | cambio de página | sharp collision |
| `rk_send` | Intro | completed |

Las vibraciones se cambian en `src/RadialKeysPlugin/package/events/extra/eventMapping.yaml`.

## Límites conocidos

- La pantalla completa exclusiva tapa cualquier ventana superpuesta: usa ventana sin bordes.
- Windows no deja a un proceso normal mandar teclas a uno elevado: si el juego va como administrador, RadialKeys también tiene que ir así.
- Los sistemas antitrampas pueden tratar distinto la entrada inyectada; revisa las normas de cada juego.

## Licencia

[MIT](LICENSE)
