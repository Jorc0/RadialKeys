# RadialKeys

*[Read in English](README.md)*

Un teclado en pantalla radial que se maneja solo con el ratón, como los teclados en «margarita» de las consolas. Escribe en la ventana que tenga el foco, incluidos casi todos los juegos, y nunca le quita ese foco. Con un Logitech MX Master 4, cada tecla, botón y cambio de página se nota en el motor háptico del ratón.

> Versión 1.2 para Windows 10/11 ([qué ha cambiado](CHANGELOG.md), en inglés). **¿Lo has probado? [Cuéntanos qué tal](https://github.com/Jorc0/RadialKeys/issues/new?template=feedback.yml)**, aunque sea en dos líneas: es la única forma de saber si funciona más allá de un PC. Los fallos van a [issues](https://github.com/Jorc0/RadialKeys/issues/new?template=bug.yml) y las preguntas e ideas a [discussions](https://github.com/Jorc0/RadialKeys/discussions).

## Cómo se usa

Pulsa el atajo (por defecto `Ctrl+Alt+Shift+K`; lo ideal es asignarlo a un botón del ratón en Logi Options+). El teclado aparece alrededor del cursor. Hay dos formas de manejarlo; se cambia en el menú de la bandeja (*Manejo*) o con `control` en `settings.json`.

![Apuntar y hacer clic (izquierda) y joystick (derecha)](docs/images/modes.png)

**Apuntar y hacer clic** (por defecto). El teclado tiene su propio puntero: mueve el ratón hasta una tecla y haz clic, como en cualquier teclado en pantalla. Cada punto del anillo pertenece a la tecla más cercana, así que es difícil fallar.

| Entrada | Qué hace |
|---|---|
| Clic izquierdo | pulsa lo que hay bajo el puntero: una tecla, el centro (página siguiente) o un botón |
| Botones Borrar / Espacio / Intro / Cerrar | lo que dicen; manteniendo Borrar sigue borrando |
| Clic fuera del teclado, clic derecho o `Esc` | cerrar |
| Rueda | página anterior / siguiente |

**Joystick.** El ratón hace de joystick, como en los teclados de las consolas: lo empujas hacia un grupo de cuatro y el botón que pulsas elige la tecla. No hay que apuntar a nada, así que con práctica es rápido y se puede hacer sin mirar. El grupo elegido enseña un ratoncito junto a cada tecla con encendida la parte que la escribe.

| Entrada | Con un grupo elegido | En el centro |
|---|---|---|
| Clic izquierdo / derecho | tecla de la izquierda / derecha | espacio / borrar (manteniendo, sigue borrando) |
| Rueda arriba / abajo | tecla de arriba / abajo | página anterior / siguiente |
| `Esc` o el atajo otra vez | cerrar | cerrar |

En los dos modos:

| Entrada | Qué hace |
|---|---|
| Botones laterales atrás / adelante | Retroceso (manteniendo, sigue borrando) / espacio |
| Clic central | Intro (cierra, por defecto) |
| Rueda horizontal | ← / → |

Esto es lo que hacen los botones de fábrica. A ellos, y al clic derecho en el modo apuntar y hacer clic, se les puede dar otra función, como Mayús o la página de símbolos: ver [Botones del ratón](#botones-del-ratón).

Mientras el teclado está abierto, el cursor de verdad se queda quieto y se tragan todos los eventos del ratón, para que el juego de debajo no reaccione. Los botones que ya estaban pulsados al abrirlo se sueltan con normalidad: no se queda nada enganchado.

Los caracteres que existen en la distribución de teclado activa se mandan como códigos de escaneo (los entienden los juegos que leen el teclado en bruto); el resto, como Unicode.

![Temas incluidos](docs/images/themes.png)

Trae cinco temas (predeterminado, futurista, plano claro, plano oscuro y alto contraste), y hacer uno propio es un archivo JSON: ver [docs/THEMES.es.md](docs/THEMES.es.md).

## Piezas

| Proyecto | Qué es |
|---|---|
| `src/RadialKeys.App` | El teclado: ventana superpuesta WPF, gancho de ratón de bajo nivel, envío de teclas, icono de bandeja y atajo. Funciona por sí solo. |
| `src/RadialKeysPlugin` | Plugin del Logi Actions SDK: arranca la app, añade la acción «Teclado radial» para el Actions Ring y reproduce los eventos hápticos en el MX Master 4. |
| `src/RadialKeys.Core` | Distribuciones, temas, traducciones, geometría del teclado y detección de lo que hay bajo el puntero, ajustes y protocolo de la tubería. |
| `tests/RadialKeys.Core.Tests` | Pruebas unitarias del núcleo. |

La app y el plugin hablan por una tubería con nombre por sesión (`RadialKeys-<sesión>`), una línea UTF-8 por mensaje. El plugin solo manda `toggle`, y `quit` cuando se descarga; `open` y `close` llegan desde la línea de comandos, que puede mandar los cuatro. La app contesta con `haptic <evento>`.

## Instalar

Descarga `RadialKeys_<versión>.lplug4` de [Releases](https://github.com/Jorc0/RadialKeys/releases) y haz doble clic: lo instala Logi Plugin Service, y el plugin arranca el teclado. El paquete no viene del Logi Marketplace, así que el instalador puede avisar de ello. En Logi Options+, asigna a un botón del ratón la acción *Teclado radial* o el atajo. Si la acción no aparece ahí, reinicia Logi Plugin Service desde los ajustes de Options+; si sigue sin aparecer, activa el modo desarrollador como se explica en [Compilar y ejecutar](#compilar-y-ejecutar). Necesita Logi Options+ con Logi Plugin Service 6.4 o posterior; nada más, el teclado lleva su propio .NET.

## Compilar y ejecutar

Requisitos: Windows 10/11, el SDK de .NET 10 y, para el plugin, Logi Options+ con Logi Plugin Service 6.4 o posterior.

```powershell
dotnet build RadialKeys.slnx
dotnet test RadialKeys.slnx
```

La compilación Debug enlaza el plugin en Logi Plugin Service (`%LOCALAPPDATA%\Logi\LogiPluginService\Plugins\RadialKeysPlugin.link`) y le pide que lo recargue; el plugin arranca la app. Si Logi Plugin Service no lo carga, activa el modo desarrollador con `logiplugintool devmode set true`; [LogiPluginTool](https://logitech.github.io/actions-sdk-docs/csharp/plugin-development/introduction/) se instala con `dotnet tool install --global LogiPluginTool`. `scripts/dev.ps1 -Test` cierra la app, recompila y pasa las pruebas de una vez.

Sin software de Logitech, ejecuta directamente `bin/app/Debug/RadialKeys.exe`: funciona todo menos la vibración.

`scripts/pack.ps1` genera el paquete Release en `artifacts/`: la app va autocontenida, así que no hace falta instalar .NET. Después, `scripts/sandbox-test.ps1` prueba esa compilación en un Windows limpio dentro de Windows Sandbox (sin .NET ni software de Logitech) y deja vistas previas, una captura y el registro en `artifacts/sandbox`.

Línea de comandos: `RadialKeys.exe --toggle | --open | --close | --quit` pasa la orden a la instancia que ya está en marcha.

## Ajustes

Los ajustes, los registros y tus propias distribuciones, temas y traducciones están en `%APPDATA%\RadialKeys` (o en `RADIALKEYS_HOME`, si existe esa variable). `settings.json` se crea la primera vez:

| Clave | Por defecto | Qué hace |
|---|---|---|
| `language` | `auto` | Idioma de la interfaz (`auto` sigue a Windows). |
| `layout` | `auto` | Distribución (`auto` sigue al idioma). |
| `hotkey` | `Ctrl+Alt+Shift+K` | Atajo global; cualquier nombre de tecla de WPF, p. ej. `F13`. |
| `anchor` | `cursor` | `cursor` o `center` (centro del monitor). |
| `inputMode` | `auto` | `auto` (códigos de escaneo cuando se puede) o `unicode`. |
| `theme` | `default` | Tema (ver [docs/THEMES.es.md](docs/THEMES.es.md)). |
| `control` | `pointer` | `pointer` (apuntar y hacer clic) o `stick` (joystick). |
| `pointerSpeed` | `1.0` | Velocidad del puntero respecto al cursor normal. |
| `travel` | `140` | Joystick: recorrido del ratón, en píxeles, para llegar a un grupo. |
| `deadzone` | `0.35` | Joystick: parte de `travel` que todavía cuenta como centro. |
| `closeAfterEnter` | `true` | Cerrar el teclado tras pulsar Intro. |
| `scale` | `1.0` | Tamaño del teclado. |
| `buttons` | ver [Botones del ratón](#botones-del-ratón) | Qué hace cada botón del ratón. |

Tras editarlos, usa «Recargar ajustes» en el menú de la bandeja.

## Botones del ratón

Las mayúsculas (ABC) y los números y símbolos (123) son páginas del mismo teclado. Se pasa a ellas con la rueda (en el modo apuntar y hacer clic, también haciendo clic en el centro), y siguen ahí hasta que vuelves a pasar página. Un botón puede traer una página solo un momento, como hace la tecla Mayús:

- **Mantenlo pulsado** y la página dura mientras no lo sueltes: mantener, escribir `H`, soltar.
- **Púlsalo y suéltalo** y la página dura solo hasta la siguiente tecla del anillo; después el teclado vuelve solo a la de antes, así que no hace falta tener nada pulsado mientras apuntas. Un espacio, un Intro o un borrado por el camino no la gastan. Si vuelves a pulsarlo antes de escribir, se cancela.

![Mayús pulsado una vez: mayúsculas para una tecla (izquierda) y vuelta sola a las minúsculas (derecha)](docs/images/shift.png)

Los puntitos del centro son las páginas, y el relleno es la que se ve. Mientras dura una página traída así, el punto de la página a la que vas a volver se ve hueco, solo con el borde.

De fábrica ningún botón lo hace, porque todos tienen ya su función. Para cambiar uno, elige *Abrir carpeta de ajustes* en el menú de la bandeja, abre `settings.json` con el Bloc de notas, cambia ese botón en el bloque `buttons`, guarda y elige *Recargar ajustes*. Si el archivo no tiene bloque `buttons` (lo creó una versión anterior), añádelo antes de la última `}`, con una coma al final de la línea de encima. Los botones que no pongas se quedan como vienen de fábrica. Este ejemplo pone Mayús en el botón lateral de atrás y los símbolos en el de adelante; las otras cuatro líneas son las de fábrica:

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

| Botón | Por defecto | En el ratón |
|---|---|---|
| `right` | `close` | Clic derecho. Solo en el modo apuntar y hacer clic; en modo joystick elige teclas. |
| `middle` | `enter` | Clic central (pulsar la rueda). |
| `back` | `backspace` | Botón lateral de atrás. |
| `forward` | `space` | Botón lateral de adelante. |
| `wheelLeft` | `left` | Rueda horizontal hacia la izquierda, o la rueda inclinada a la izquierda. |
| `wheelRight` | `right` | Rueda horizontal hacia la derecha, o la rueda inclinada a la derecha. |

| Acción | Qué hace |
|---|---|
| `shift` | Trae las mayúsculas (ABC, la página llamada `upper`). En esa página trae las minúsculas (abc), como Mayús con el Bloq Mayús activado. |
| `symbols` | Trae los números y símbolos (123, la página llamada `symbols`). En esa página trae las minúsculas (abc). |
| `page:<id>` | Trae una página de la distribución por su id: `lower`, `upper`, `symbols`, y `accents` en la distribución española; por ejemplo, `page:accents`. En tus distribuciones, el `id` de la página. |
| `enter`, `backspace`, `space` | Pulsa Intro, Retroceso o Espacio. `backspace` sigue borrando mientras mantienes el botón. |
| `left`, `right` | Pulsa la flecha ← o →. |
| `nextPage`, `previousPage` | Pasa de página, como la rueda. |
| `close` | Cierra el teclado. |
| `none` | Nada. |

Conviene saber:

- El clic izquierdo y la rueda son los mandos propios del teclado y no se pueden cambiar. Tampoco el clic derecho en modo joystick, que allí elige teclas y, en el centro, borra.
- La rueda horizontal no tiene «soltar», así que una página traída con ella dura siempre una tecla, y volver a mover la rueda no la cancela.
- Puedes dejar Intro o el espacio sin botón. En el modo apuntar y hacer clic, los botones *Intro* y *Espacio* de la barra siguen escribiéndolos. En modo joystick la barra solo indica qué botón hace cada cosa: el clic izquierdo en el centro sigue escribiendo un espacio, pero si ningún botón tiene `enter` no hay forma de escribir Intro, y la barra muestra ↩ —.
- Si Logi Options+ u otro programa del ratón le ha dado otra función a un botón, a RadialKeys ya no le llega como ese botón y no puede usarlo. Devuélvelo antes a su función normal en ese programa.
- Si una acción está mal escrita, sale un aviso del icono de la bandeja al cargar los ajustes y, hasta que la corrijas, RadialKeys usa los valores de fábrica de todos los ajustes, no solo de los botones. Corrige el archivo antes de elegir nada en el menú de la bandeja: si no, se guardan encima los de fábrica y tu versión queda en `settings.json.bak`.
- Hay dos errores que no avisan: un nombre de botón que no está en la tabla de arriba se pasa por alto, y un `page:` que la distribución no tiene deja el botón sin hacer nada.

## Traducir y añadir distribuciones

Las dos cosas son JSON que se cargan al arrancar, sin recompilar. Deja el archivo en `layouts/` o `locales/` junto al ejecutable, o en tu carpeta de ajustes para sustituir uno de los que vienen.

- **Traducciones** (`assets/locales/<cultura>.json`): copia `en.json` y traduce los valores. Las claves que falten salen en inglés; `es-AR` cae en `es` y luego en `en`.
- **Distribuciones** (`assets/layouts/<id>.json`): una lista de páginas, cada una con 8 pétalos exactos (en el sentido de las agujas del reloj desde arriba) de hasta 4 teclas en el orden *izquierda, derecha, arriba, abajo*, tal como se dibujan dentro del pétalo. Una tecla es texto literal, `""` para nada, o el nombre de una tecla entre llaves: `{Enter}`, `{Backspace}`, `{Tab}`, `{Escape}`, `{Space}`, `{Left}`, `{Right}`, `{Up}`, `{Down}`, `{Home}`, `{End}`, `{Delete}`. Una página puede derivarse de otra anterior con `"from": "lower", "transform": "upper"`.

Los textos del propio plugin se traducen con archivos XLIFF en `src/RadialKeysPlugin/package/localization` (ver la [guía de localización del SDK](https://logitech.github.io/actions-sdk-docs/csharp/plugin-features/plugin-localization/)).

## Eventos hápticos

| Evento | Cuándo | Vibración por defecto |
|---|---|---|
| `rk_open` | se abre el teclado | damp state change |
| `rk_close` | se cierra | subtle collision |
| `rk_hover` | el puntero pasa a otra tecla o botón | subtle collision |
| `rk_type` | se manda un carácter o tecla | sharp state change |
| `rk_erase` | Retroceso | damp collision |
| `rk_page` | cambio de página | sharp collision |
| `rk_send` | Intro | completed |

Las vibraciones se cambian en `src/RadialKeysPlugin/package/events/extra/eventMapping.yaml`.

## Límites conocidos

- La pantalla completa exclusiva tapa cualquier ventana superpuesta: usa ventana sin bordes.
- Windows no deja a un proceso normal mandar teclas a uno elevado: cuando la ventana activa va como administrador, RadialKeys muestra un aviso en vez de abrirse. Si el juego va como administrador, RadialKeys también tiene que ir así.
- Los sistemas antitrampas pueden tratar distinto la entrada inyectada; revisa las normas de cada juego.

## Privacidad

RadialKeys no recoge nada ni se conecta a la red. Mientras el teclado está abierto, lee el ratón para manejarlo y manda a la ventana activa las teclas que eliges; nada de eso se guarda. Solo escribe su archivo de ajustes y un registro local (arranques, ajustes, en qué punto de la pantalla se abrió el teclado y errores; nunca el texto escrito), los dos en la carpeta de ajustes. Además, el .NET que lleva incluido desempaqueta sus bibliotecas nativas en la carpeta temporal la primera vez que se ejecuta.

## Apoyar

RadialKeys es gratis y lo seguirá siendo. Si te es útil, puedes invitarme a un café en [Ko-fi](https://ko-fi.com/jorc0) o [Buy Me a Coffee](https://buymeacoffee.com/jorc0).

## Licencia

[MIT](LICENSE)
