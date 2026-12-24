Clipper tiene un instalador para Windows y un paquete para Linux. Los dos están en la página de la [última versión publicada](https://github.com/crossvoice/CrossVoiceClipper/releases/latest). Ninguno descarga nada al instalar: el motor y los modelos llegan en el [primer inicio](Primer-inicio).

## Antes de instalar

- **Windows:** Windows 10 (versión 1809 o posterior) o Windows 11, x64.
- **Linux:** Ubuntu 24.04 o 26.04 (Kubuntu incluido), x86-64.
- Una tarjeta gráfica NVIDIA con el controlador al día (en Windows, el 572.61 o posterior; en Linux, el 570.124.06 o posterior; compruébalo con `nvidia-smi`). En las [Preguntas frecuentes](Preguntas-frecuentes) verás qué tarjetas funcionan.
- Unos 40 GB libres para los modelos (en Linux, cuenta con unos 45 GB); unos 15 GB (20 en Linux) con Qwen 3.5 4B, el más ligero.

## Windows

Descarga `CrossVoiceClipper-<versión>-windows-x64-setup.exe`.

1. Ejecuta el instalador. Instala solo para tu usuario, así que no necesita permisos de administrador ni muestra el aviso de UAC.
2. Lee la licencia y continúa.
3. En «¿Cómo quieres usar Clipper?», elige «En su ventana» (la aplicación de escritorio), «En el navegador» o «Las dos». Las dos formas se instalan siempre; esto solo elige los accesos del menú Inicio. Marca «Poner los accesos también en el escritorio» si los quieres también ahí.
4. Termina y abre Clipper desde la última página o desde el menú Inicio.

El programa va a `%LOCALAPPDATA%\Programs\CrossVoice Clipper`.

### SmartScreen

El instalador y la aplicación están firmados. Aun así, Windows SmartScreen puede mostrar un aviso con un archivo descargado de internet; comprueba que muestra un editor verificado antes de seguir. Si dice que el editor es desconocido, no ejecutes el archivo: descárgalo otra vez de la página de la versión y [compruébalo](#comprobar-la-descarga).

### Actualizar

Descarga el instalador nuevo y ejecútalo sobre tu instalación. Si Clipper está abierto, el instalador lo cierra antes (la ventana y la versión del navegador). Tus proyectos, tu biblioteca, los modelos descargados y tus ajustes no se tocan, y se mantiene tu elección de accesos.

La primera vez que abres un proyecto con una versión nueva, Clipper lo pone al día por sí solo. Si algo lo interrumpe a medias, el proyecto queda como estaba y se vuelve a intentar al abrirlo. Una vez puesto al día, una versión anterior de Clipper puede no abrirlo: te lo dice y no lo cambia.

Clipper te avisa cuando hay una versión más nueva: en la barra de título de la ventana aparece «Hay una nueva versión disponible» con «Descargar», que abre la página de la versión. Nunca descarga ni instala nada por sí solo.

### Desinstalar

Desinstálalo desde la Configuración de Windows, en las aplicaciones instaladas. Clipper te pide confirmación en su propia ventana:

- **Tu biblioteca nunca se borra**, con tus proyectos y clips.
- «Borrar también los datos de Clipper» viene sin marcar. Márcalo para quitar también el motor y los modelos (unos 38 GB con el modelo de lenguaje recomendado), los ajustes y el índice de proyectos. Déjalo sin marcar si vas a volver a instalar Clipper.

## Linux

Descarga `crossvoice-clipper-<versión>-linux-x64.tar.gz`. En Linux, Clipper funciona en tu navegador (consulta [Usarlo en el navegador](Usarlo-en-el-navegador)).

1. Instala las bibliotecas que necesita el modelo de lenguaje, si no las tienes:
   ```sh
   sudo apt install libvulkan1 libgomp1
   ```
2. Descomprime el archivo y, dentro de su carpeta, ejecuta el instalador con tu usuario (nunca con `sudo`):
   ```sh
   sh install.sh
   ```
3. Responde si quieres también un acceso en el escritorio (sí, si no dices otra cosa).
4. Abre «CrossVoice Clipper» desde el menú de aplicaciones. Se abre en tu navegador predeterminado, en `127.0.0.1`.

El programa va a `~/.local/opt/crossvoice-clipper`. `install.sh` solo avisa de los requisitos que faltan; nunca instala paquetes del sistema por ti.

### Actualizar

Descomprime el paquete más nuevo y vuelve a ejecutar su `install.sh`. Si Clipper está en marcha, se cierra antes, tras preguntarte. Tus datos y tu biblioteca no se tocan.

### Desinstalar

```sh
sh ~/.local/opt/crossvoice-clipper/uninstall.sh
```

Primero pregunta si borrar también los datos de Clipper (no, si no dices otra cosa). Después quita el programa, la entrada del menú, el icono y el acceso del escritorio. Tu biblioteca nunca se borra.

## Dónde están tus datos

| Qué | Windows | Linux |
| --- | --- | --- |
| El programa | `%LOCALAPPDATA%\Programs\CrossVoice Clipper` | `~/.local/opt/crossvoice-clipper` |
| Los datos de Clipper: motor, modelos, ajustes, diagnóstico | `%LOCALAPPDATA%\CrossVoiceClipper` | `~/.local/share/CrossVoiceClipper` |
| Tu biblioteca: proyectos, fuentes y clips | La carpeta que eliges en el primer inicio | La carpeta que eliges en el primer inicio |
| Exportaciones | La carpeta de exportación de [Ajustes](Ajustes) | La carpeta de exportación de [Ajustes](Ajustes) |

Instalar, actualizar y desinstalar nunca tocan la biblioteca.

## Comprobar la descarga

Cada archivo de la página de la versión tiene al lado un archivo `.sha256`. Descarga los dos en la misma carpeta y compáralos.

En Windows, en PowerShell:

```powershell
Get-FileHash .\CrossVoiceClipper-<versión>-windows-x64-setup.exe -Algorithm SHA256
```

El valor que aparece debe ser igual al del archivo `.sha256` (da igual que esté en mayúsculas o minúsculas).

En Linux:

```sh
sha256sum -c crossvoice-clipper-<versión>-linux-x64.tar.gz.sha256
```

Debe decir `OK`.

*[English](Installing)*
