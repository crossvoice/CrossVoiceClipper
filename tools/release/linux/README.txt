CrossVoice Clipper for Linux · CrossVoice Clipper para Linux
==============================================================

English
-------

CrossVoice Clipper runs on your PC and opens in your web browser. It is made for Ubuntu 24.04 and 26.04 (Kubuntu
included) on x86-64.

Before installing:
  - an NVIDIA graphics card with its driver, 570.124.06 or later (check it with: nvidia-smi);
  - the Vulkan loader and OpenMP, for the language model: sudo apt install libvulkan1 libgomp1
  - libicu, which every Ubuntu desktop has (libicu74 on Ubuntu 24.04);
  - about 20 GB free for the models that the first start downloads.

Install or update, as your user (never with sudo):
  sh install.sh

The program goes to ~/.local/opt/crossvoice-clipper (or to crossvoice-clipper inside a folder given after
install.sh) and appears in the applications menu as «CrossVoice Clipper». Running install.sh from a newer package updates it; your data
(~/.local/share/CrossVoiceClipper) and your library are not touched.

Uninstall:
  sh ~/.local/opt/crossvoice-clipper/uninstall.sh

It asks whether to delete Clipper's data too (no by default). Your library is never deleted.

Licenses: LICENSE and NOTICE (CrossVoice Clipper, Apache-2.0) and THIRD-PARTY-NOTICES.txt.

Español
-------

CrossVoice Clipper funciona en tu PC y se abre en tu navegador. Está hecho para Ubuntu 24.04 y 26.04 (Kubuntu
incluido) en x86-64.

Antes de instalar:
  - una tarjeta gráfica NVIDIA con su controlador, el 570.124.06 o posterior (compruébalo con: nvidia-smi);
  - el cargador de Vulkan y OpenMP, para el modelo de lenguaje: sudo apt install libvulkan1 libgomp1
  - libicu, que tiene cualquier escritorio de Ubuntu (libicu74 en Ubuntu 24.04);
  - unos 20 GB libres para los modelos que descarga el primer inicio.

Instalar o actualizar, con tu usuario (nunca con sudo):
  sh install.sh

El programa va a ~/.local/opt/crossvoice-clipper (o a crossvoice-clipper dentro de la carpeta que pongas después
de install.sh) y aparece en el menú de aplicaciones como «CrossVoice Clipper». Ejecutar install.sh de un paquete más nuevo lo actualiza; tus datos
(~/.local/share/CrossVoiceClipper) y tu biblioteca no se tocan.

Desinstalar:
  sh ~/.local/opt/crossvoice-clipper/uninstall.sh

Pregunta si borrar también los datos de Clipper (no, si no dices otra cosa). Tu biblioteca nunca se borra.

Licencias: LICENSE y NOTICE (CrossVoice Clipper, Apache-2.0) y THIRD-PARTY-NOTICES.txt.
