# Buscador de Libros del Sr. Momo 5000

**Busca un libro en [www.mrmomo.es](https://www.mrmomo.es), guarda su ficha en PDF, DOCX u ODT y compra el libro directamente desde la web.**

[Español](README.md) · [English](README.en.md) · [Bable](README.ast.md)

**Página del proyecto:** <https://bender35.github.io/buscador-de-libros-del-sr-momo-5000/>

---

## Índice

- [Qué hace](#qué-hace)
- [Características](#características)
- [Requisitos](#requisitos)
- [Descarga](#descarga)
- [Uso en Linux](#uso-en-linux)
- [Uso en Windows](#uso-en-windows)
- [Ejemplos de uso](#ejemplos-de-uso)
- [Formatos de salida](#formatos-de-salida)
- [Cómo funciona](#cómo-funciona)
- [Compilar y verificar](#compilar-y-verificar)
- [Mirror GitHub ↔ GitLab](#mirror-github--gitlab)
- [Estructura del proyecto](#estructura-del-proyecto)
- [Solución de problemas](#solución-de-problemas)
- [Aviso legal](#aviso-legal)
- [Licencia](#licencia)

## Qué hace

El programa descarga el catálogo público de Mr. Momo, busca por palabra, título,
autoría o ISBN y muestra la ficha del libro elegido. Desde el menú puedes:

1. Guardar la ficha en **PDF**.
2. Guardar la ficha en **DOCX**.
3. Guardar la ficha en **ODT**.
4. Guardar los tres formatos a la vez.
5. **Comprar el libro**: abre el enlace de compra oficial de `libros.cc`.
6. **Buscar en más librerías**: comprueba dónde está el libro en Todos tus
   libros, Agapea, Casa del Libro, Iberlibro, Amazon, FNAC, El Corte Inglés y
   Google Books, y abre la tienda que prefieras.

La ficha guardada incluye título, autoría, colección, clasificación, año,
páginas, encuadernación, tamaño, ISBN, precio, sinopsis, enlaces y la fecha de
generación. No reproduce el contenido del libro: es una ficha informativa.

## Características

- Búsqueda sobre más de **1.100 títulos** del catálogo de Mr. Momo.
- Búsqueda **sin acentos y sin distinguir mayúsculas**.
- Búsqueda por **ISBN** y por autoría.
- Ficha detallada descargada de la página del libro.
- Exportación **PDF, DOCX y ODT** sin dependencias externas.
- Enlace de compra oficial abierto en el navegador.
- Búsqueda en **9 librerías online** por ISBN (o título y autoría si falta),
  con comprobación de disponibilidad y apertura de la tienda elegida.
- Caché local del catálogo durante 6 horas para no castigar la web.
- Versión **Linux** en Python 3 (solo biblioteca estándar).
- Versión **Windows** en **.NET 10** (ejecutable autocontenido).
- Autocomprobación integrada: `--selftest`.
- Pruebas unitarias e integración real contra la web.
- Mirror automático bidireccional entre GitHub y GitLab.

## Requisitos

### Linux

- Python **3.10 o superior** (probado con Python 3.15).
- No hace falta instalar nada más: el programa usa la biblioteca estándar.
- Opcional: `libreoffice` para comprobar visualmente DOCX/ODT, y `wine` solo
  para probar el ejecutable de Windows desde Linux.

### Windows

- Windows 10/11 de 64 bits.
- El **.exe autocontenido** no necesita instalar .NET.
- Para compilar desde el código: **.NET SDK 10**.
- Para el lanzador de desarrollo: .NET SDK 10.

## Descarga

Descarga la última versión desde:

- GitHub: <https://github.com/BENDER35/buscador-de-libros-del-sr-momo-5000/releases/latest>
- GitLab: <https://gitlab.com/BENDER_5000/buscador-de-libros-del-sr-momo-5000/-/releases>

Archivos publicados:

| Archivo | Contenido |
| --- | --- |
| `buscador-de-libros-sr-momo-5000-linux-x64.zip` | Script de Linux, lanzador, README y licencia |
| `buscador-de-libros-sr-momo-5000-windows-x64.zip` | Ejecutable de Windows autocontenido, README y licencia |
| `buscador-de-libros-sr-momo-5000_1.1.0_all.deb` | Paquete Debian/Ubuntu con la versión Linux |

## Uso en Linux

### Opción A: paquete .deb

```bash
sudo dpkg -i buscador-de-libros-sr-momo-5000_1.1.0_all.deb
buscador-de-libros-sr-momo-5000
```

Si faltara alguna dependencia:

```bash
sudo apt-get install -f
```

### Opción B: desde el ZIP

```bash
unzip buscador-de-libros-sr-momo-5000-linux-x64.zip
cd buscador-de-libros-sr-momo-5000-linux-x64
./buscador-de-libros-sr-momo-5000
```

### Opción C: desde el código

```bash
python3 "linux/buscador de libros del sr momo 5000.py"
```

## Uso en Windows

### Opción A: ejecutable

1. Descarga `buscador-de-libros-sr-momo-5000-windows-x64.zip`.
2. Descomprímelo.
3. Ejecuta **`Buscador de Libros del Sr Momo 5000.exe`**.

No hace falta instalar .NET: el ejecutable es autocontenido.

### Opción B: desde el código

```bat
cd windows
dotnet run --project BuscadorLibrosSrMomo5000\BuscadorLibrosSrMomo5000.csproj
```

O usa el lanzador `windows\Buscador de Libros del Sr Momo 5000.cmd`.

## Ejemplos de uso

```bash
# Modo interactivo
python3 "linux/buscador de libros del sr momo 5000.py"

# Buscar y listar resultados
python3 "linux/buscador de libros del sr momo 5000.py" -q "ministerio"

# Buscar, elegir el primer resultado y guardar PDF, DOCX y ODT
python3 "linux/buscador de libros del sr momo 5000.py" \
  -q "ministerio" -s 1 -f all

# Buscar por ISBN y abrir el enlace de compra
python3 "linux/buscador de libros del sr momo 5000.py" \
  -q "9791387817220" -s 1 --buy

# Buscar el libro en otras librerías online
python3 "linux/buscador de libros del sr momo 5000.py" \
  -q "ministerio" -s 1 --stores

# Guardar en una carpeta concreta
python3 "linux/buscador de libros del sr momo 5000.py" \
  -q "momo" -s 2 -f pdf -o ~/Documentos/mis_fichas
```

En Windows, sustituye el comando por el `.exe`:

```bat
"Buscador de Libros del Sr Momo 5000.exe" -q "ministerio" -s 1 -f all
```

### Opciones

| Opción | Descripción |
| --- | --- |
| `-q`, `--query TEXTO` | Palabra, título, autoría o ISBN |
| `-f`, `--format FORMATO` | `pdf`, `docx`, `odt` o `all` |
| `-s`, `--select N` | Número de resultado (1, 2, 3...) |
| `-o`, `--output CARPETA` | Carpeta de salida (por defecto `documentos`) |
| `--limit N` | Máximo de resultados (por defecto 20) |
| `--buy` | Abre el enlace de compra del libro |
| `--stores`, `--tiendas` | Busca el libro en otras librerías online |
| `--no-check` | Con `--stores`, muestra los enlaces sin comprobar disponibilidad |
| `--refresh` | Ignora la caché y vuelve a descargar el catálogo |
| `--selftest` | Comprueba documentos y conexión con la web |
| `--version` | Muestra la versión |
| `-h`, `--help` | Muestra la ayuda |

## Formatos de salida

Los tres formatos se generan con código propio, sin depender de LibreOffice,
Microsoft Word ni librerías externas:

- **PDF 1.4**: A4, fuentes Helvetica, texto con acentos y saltos de página.
- **DOCX**: OOXML válido, estilos, hipervínculo de compra y metadatos.
- **ODT**: OpenDocument Text 1.2, `mimetype` sin comprimir y estilos.

Los archivos se guardan en la carpeta `documentos` por defecto, con un nombre
seguro derivado del título.

## Cómo funciona

1. Descarga `https://www.mrmomo.es/catalogo`.
2. Extrae la lista de libros que la web incluye en su payload de Next.js.
3. Busca localmente por título, autoría, colección, clasificación, ISBN y año.
4. Al elegir un libro, descarga su página `/libros/<slug>` y extrae la ficha.
5. Genera el documento en el formato elegido.
6. Para comprar, abre el enlace oficial que aparece en la ficha
   (`https://libros.cc/...`). El menú y `--stores` permiten además consultar
   el ISBN en otras librerías online y abrir la que prefieras.

No se usa ninguna API privada, ni cookies, ni inicio de sesión. El catálogo se
cachea 6 horas en:

- Linux: `~/.cache/buscador-momo5000/catalogo.json`
- Windows: `%LOCALAPPDATA%\buscador-momo5000\catalogo.json`

## Compilar y verificar

### Linux

```bash
# Pruebas unitarias (sin red)
python3 -m unittest discover -s tests -v

# Pruebas unitarias + catálogo real
MOMO_LIVE=1 python3 -m unittest discover -s tests -v

# Autocomprobación del programa
python3 "linux/buscador de libros del sr momo 5000.py" --selftest
```

### .NET

```bash
dotnet build -c Release windows/BuscadorLibrosSrMomo5000/BuscadorLibrosSrMomo5000.csproj
dotnet run -c Release --project windows/BuscadorLibrosSrMomo5000/BuscadorLibrosSrMomo5000.csproj -- --selftest
```

### Ejecutable de Windows desde Linux

```bash
dotnet publish -c Release -r win-x64 --self-contained true \
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true \
  -p:EnableCompressionInSingleFile=true \
  -o dist/windows windows/BuscadorLibrosSrMomo5000/BuscadorLibrosSrMomo5000.csproj

wine "dist/windows/Buscador de Libros del Sr Momo 5000.exe" --selftest
```

### Verificación completa

```bash
./tests/integration.sh
```

El script comprueba:

- Pruebas unitarias de Python.
- Autocomprobación de Python.
- Búsqueda real y exportación PDF/DOCX/ODT.
- Apertura de DOCX/ODT con LibreOffice (si está instalado).
- Compilación y autocomprobación de .NET.
- Publicación del `.exe` de Windows y ejecución con Wine (si está instalado).

### Crear la release

```bash
./packaging/build-release.sh
```

Genera en `dist/` los ZIP de Linux y Windows, el `.deb` y los archivos de
verificación.

## Mirror GitHub ↔ GitLab

El proyecto se publica en:

- GitHub: <https://github.com/BENDER35/buscador-de-libros-del-sr-momo-5000>
- GitLab: <https://gitlab.com/BENDER_5000/buscador-de-libros-del-sr-momo-5000>

El mirror es **automático y bidireccional**:

- **GitHub → GitLab**: `.github/workflows/mirror-to-gitlab.yml` sincroniza en
  cada push y también cada 10 minutos, por si hay cambios hechos en GitLab.
- **GitLab → GitHub**: el **push mirror nativo de GitLab** (Settings →
  Repository → Mirroring repositories) empuja cada cambio a GitHub sin gastar
  minutos de CI.
- Como respaldo, `.gitlab-ci.yml` puede sincronizar GitLab → GitHub de forma
  manual con `RUN_GITLAB_CI=1` si el push mirror no estuviera disponible.
- Ambos lados comparan el SHA antes de empujar, así que un push de espejo que
  no aporta cambios termina sin bucle.
- Si las ramas divergen, el flujo de GitHub crea un merge y sincroniza ambos
  lados.

Para que funcione, el repositorio de GitHub necesita el secreto
`GITLAB_TOKEN`, el push mirror de GitLab necesita un token de GitHub con
permiso de escritura y el proyecto de GitLab necesita la variable opcional
`GITHUB_TOKEN` para el respaldo por CI.

## Estructura del proyecto

```text
buscador-de-libros-del-sr-momo-5000/
├── linux/
│   ├── buscador de libros del sr momo 5000.py   # versión Linux (Python)
│   └── buscador de libros del sr momo 5000      # lanzador
├── windows/
│   ├── Buscador de Libros del Sr Momo 5000.cmd  # lanzador de desarrollo
│   └── BuscadorLibrosSrMomo5000/                # proyecto .NET
├── tests/
│   ├── test_python.py
│   └── integration.sh
├── packaging/
│   ├── build-release.sh
│   └── debian/
├── .github/workflows/
│   ├── ci.yml
│   └── mirror-to-gitlab.yml
├── .gitlab-ci.yml
├── docs/
│   ├── index.html                               # página de GitHub Pages
│   ├── assets/                                  # CSS e imágenes de la página
│   └── verification.md
├── CHANGELOG.md
├── README.md
├── README.en.md
├── README.ast.md
└── LICENSE
```

## Solución de problemas

### “No se pudo cargar el catálogo”

Comprueba la conexión y que `https://www.mrmomo.es/catalogo` responde. Si la
web cambia su estructura, ejecuta `--selftest` y revisa el error. Como respaldo
se usa la última caché local.

### “No se han encontrado libros”

Prueba con una palabra más corta, sin acentos, o con el ISBN. La búsqueda
incluye título, autoría, colección, clasificación, ISBN y año.

### El PDF muestra algún carácter raro

El PDF usa la codificación WinAnsi (fuentes Helvetica). Los caracteres
habituales del español y la mayoría de signos tipográficos se conservan; los
emoji y símbolos exóticos se sustituyen por `?`.

### El enlace de compra no se abre

El programa abre el navegador del sistema. Si estás en un servidor sin entorno
gráfico, copia el enlace que se muestra por pantalla.

### Windows SmartScreen

El `.exe` no está firmado digitalmente. Si SmartScreen muestra un aviso, usa
“Más información → Ejecutar de todas formas” solo si confías en el archivo y
has verificado su origen.

### El mirror no sincroniza

Revisa que los secretos `GITLAB_TOKEN` y `GITHUB_TOKEN` existen y tienen
permisos de escritura. Lanza manualmente el workflow “Mirror GitHub ↔ GitLab”
desde la pestaña Actions.

## Aviso legal

Este proyecto es una herramienta **no oficial** y no está afiliado a Mr. Momo
ni a Lantia Publishing. Los datos, portadas, marcas y contenidos pertenecen a
sus respectivos titulares.

- La información se obtiene de páginas públicas.
- Las compras se realizan en las webs enlazadas (`libros.cc` y librerías
  colaboradoras). Precios y disponibilidad pueden variar; confírmalos en la
  tienda antes de comprar.
- El programa no reproduce el contenido de los libros.
- No se debe usar para extraer datos de forma masiva ni para sobrecargar la
  web. El catálogo se cachea y las peticiones son normales de navegación.

Si eres titular de derechos y quieres que se retire algún contenido, abre un
issue en el repositorio.

## Licencia

MIT. Consulta [LICENSE](LICENSE).

Hecho con cariño por **BENDER35**.


## Uso en Android

- **Termux (recomendado):** instala Termux desde F-Droid y ejecuta `pkg update && pkg install git openssh`; después clona el repositorio con `git clone <url>`.
- **Scripts de espejo para Termux:** están en `scripts/` con el sufijo `.termux.sh`:

```bash
export GITLAB_TOKEN="tu-token-de-gitlab"
./scripts/mirror-to-gitlab.termux.sh
export GH_TOKEN="tu-token-de-github"
./scripts/mirror-to-github.termux.sh
```

- Los scripts `.sh` originales también funcionan en Termux. Si alguna herramienta requiere escritorio, usa `proot-distro install ubuntu`.


## Versión Windows (.NET)

El espejo también está implementado en C#/.NET 10 en `dotnet/MirrorNet`:

```powershell
cd dotnet\MirrorNet
dotnet publish -c Release -r win-x64 --self-contained false
$env:GITLAB_TOKEN = "tu-token-de-gitlab"
.\bin\Release\net10.0\win-x64\publish\MirrorNet.exe --to=gitlab
$env:GH_TOKEN = "tu-token-de-github"
.\bin\Release\net10.0\win-x64\publish\MirrorNet.exe --to=github
```

Los repositorios de destino ya vienen configurados en `mirror.json`; también puedes indicarlos con `--repo=owner/name.git`.

<!-- PLATAFORMAS:INICIO -->
## Plataformas: Windows · Android (APK) · Termux y espejo GitHub <-> GitLab

| Plataforma | Versión en este repo | Uso |
|---|---|---|
| Linux | Programa principal del repo (`linux/buscador de libros del sr momo 5000.py`) | Ejecuta el programa como indica el README principal |
| Windows | `windows/buscador-de-libros-del-sr-momo-5000.cmd` / `windows/buscador-de-libros-del-sr-momo-5000.ps1`, o el proyecto .NET: `windows/BuscadorLibrosSrMomo5000/BuscadorLibrosSrMomo5000.csproj` | `powershell -ExecutionPolicy Bypass -File windows\buscador-de-libros-del-sr-momo-5000.ps1 --list` · `windows\buscador-de-libros-del-sr-momo-5000.cmd` |
| Android (APK) | `android/buscador-de-libros-del-sr-momo-5000.apk` (WebView + puente a Termux) | Instala el APK y pulsa «Ejecutar en Termux» (requiere Termux de F-Droid) |
| Termux | `termux/buscador-de-libros-del-sr-momo-5000.sh` | `bash termux/buscador-de-libros-del-sr-momo-5000.sh --install` · `bash termux/buscador-de-libros-del-sr-momo-5000.sh --list` · `bash termux/buscador-de-libros-del-sr-momo-5000.sh --run 1` |

- **Espejo bidireccional automático:** GitHub: https://github.com/BENDER35/buscador-de-libros-del-sr-momo-5000 · GitLab: https://gitlab.com/BENDER_5000/buscador-de-libros-del-sr-momo-5000
- GitLab → GitHub: *push mirror* nativo de GitLab (Settings → Repository → Mirroring) + respaldo `mirror-pull-gitlab.yml`.
- GitHub → GitLab: workflow `mirror-to-gitlab.yml` + `scripts/mirror.sh --to gitlab` (sin `--force`; si diverge, avisa).
- Verificar sin escribir: `bash scripts/mirror.sh --to gitlab --verify` y `bash scripts/mirror.sh --to github --verify`.
- Detalle completo y comandos de compilación: [`PLATAFORMAS.md`](PLATAFORMAS.md).
<!-- PLATAFORMAS:FIN -->

---

## Versión para Linux de bajos recursos / equipos antiguos (release aparte)

Se publica una release separada **`v2026.12.20-lowres`** pensada para equipos con pocos recursos o hardware antiguo.

### Artefactos (según el proyecto)
- `*-linux-portable.zip` / `.tar.gz`: paquete portable para Linux (scripts/JAR/binarios incluidos cuando aplica).
- `*_all.deb` / `*_amd64.deb`: paquete Debian/Ubuntu.
- `*-windows-x64.zip`: ejecutable/paquete para Windows x64 (cuando aplica).
- `*-linux-x64.zip`, `*-linux-arm64.zip`, `*-linux-armhf.zip`: binarios Linux (cuando aplica).
- `*.jar`: ejecutable Java (requiere JRE 8+), opción ligera para equipos antiguos.

### Recomendaciones para equipos antiguos / bajos recursos
- Preferir el binario/script/ JAR más simple (menor RAM/CPU).
- En Linux usar `.deb` o el paquete portable `.tar.gz`.
- Evitar modos con historial completo o ejecución paralela masiva; usar opciones de límite cuando existan.
- No requiere GPU ni servicios en segundo plano.
