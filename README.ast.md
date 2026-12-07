# Buscador de Llibros del Sr. Momo 5000

**Busca un llibru en [www.mrmomo.es](https://www.mrmomo.es), guarda la so ficha
en PDF, DOCX o ODT y merca'l llibru direutamente dende la web.**

[Español](README.md) · [English](README.en.md) · [Bable](README.ast.md)

**Páxina del proyeutu:** <https://bender35.github.io/buscador-de-libros-del-sr-momo-5000/>

> La versión n'asturianu ye una adaptación del README. Si alcuentres una
> espresión meyor, ¡mándanos una correición!

---

## Índiz

- [Qué fai](#qué-fai)
- [Carauterístiques](#carauterístiques)
- [Requisitos](#requisitos)
- [Descarga](#descarga)
- [Usu en Linux](#usu-en-linux)
- [Usu en Windows](#usu-en-windows)
- [Exemplos d'usu](#exemplos-dusu)
- [Formatos de salida](#formatos-de-salida)
- [Cómo funciona](#cómo-funciona)
- [Compilar y verificar](#compilar-y-verificar)
- [Espeyu GitHub ↔ GitLab](#espeyu-github--gitlab)
- [Estructura del proyeutu](#estructura-del-proyeutu)
- [Solución de problemes](#solución-de-problemes)
- [Avisu llegal](#avisu-llegal)
- [Llicencia](#llicencia)

## Qué fai

El programa descarga el catálogu públicu de Mr. Momo, busca por pallabra,
títulu, autoría o ISBN y amuesa la ficha del llibru escoyíu. Dende'l menú
puedes:

1. Guardar la ficha en **PDF**.
2. Guardar la ficha en **DOCX**.
3. Guardar la ficha en **ODT**.
4. Guardar los trés formatos al empar.
5. **Mercar el llibru**: abrir l'enllaz de compra oficial de `libros.cc`.
6. **Guetar n'otres llibreríes**: comprueba ónde ta el llibru en Todos tus
   libros, Agapea, Casa del Libro, Iberlibro, Amazon, FNAC, El Corte Inglés y
   Google Books, y abre la tienda que prefieras.

La ficha guardada inclúi títulu, autoría, coleición, clasificación, añu,
páxines, encuadernación, tamañu, ISBN, preciu, sinopsis, enllaces y la fecha de
xeneración. Nun reproduz el conteníu del llibru: ye una ficha informativa.

## Carauterístiques

- Gueta en más de **1.100 títulos** del catálogu de Mr. Momo.
- Gueta **ensin acentos y ensin distinguir mayúscules**.
- Gueta por **ISBN** y por autoría.
- Ficha detallada descargada de la páxina del llibru.
- Esportación **PDF, DOCX y ODT** ensin dependencies esternes.
- Enllaz de compra oficial abiertu nel navegador.
- Gueta en **9 llibreríes online** por ISBN (o títulu y autoría si falta),
  con comprobación de disponibilidad y apertura de la tienda escoyida.
- Caché llocal del catálogu mientres 6 hores pa nun castigar la web.
- Versión **Linux** en Python 3 (solo biblioteca estándar).
- Versión **Windows** en **.NET 10** (ejecutable autoconteníu).
- Autocomprobación integrada: `--selftest`.
- Pruebes unitaries ya integración real contra la web.
- Espeyu automáticu bidireccional ente GitHub y GitLab.

## Requisitos

### Linux

- Python **3.10 o superior** (probáu con Python 3.15).
- Nun fai falta instalar nada más: el programa usa la biblioteca estándar.
- Opcional: `libreoffice` pa comprobar visualmente DOCX/ODT, y `wine` solo pa
  probar l'ejecutable de Windows dende Linux.

### Windows

- Windows 10/11 de 64 bits.
- El **.exe autoconteníu** nun necesita instalar .NET.
- Pa compilar dende'l códigu: **.NET SDK 10**.
- Pal llanzador de desenvolvimientu: .NET SDK 10.

## Descarga

Descarga la última versión dende:

- GitHub: <https://github.com/BENDER35/buscador-de-libros-del-sr-momo-5000/releases/latest>
- GitLab: <https://gitlab.com/BENDER_5000/buscador-de-libros-del-sr-momo-5000/-/releases>

Ficheros publicaos:

| Ficheru | Conteníu |
| --- | --- |
| `buscador-de-libros-sr-momo-5000-linux-x64.zip` | Script de Linux, llanzador, README y llicencia |
| `buscador-de-libros-sr-momo-5000-windows-x64.zip` | Ejecutable de Windows autoconteníu, README y llicencia |
| `buscador-de-libros-sr-momo-5000_1.0.0_all.deb` | Paquete Debian/Ubuntu cola versión Linux |

## Usu en Linux

### Opción A: paquete .deb

```bash
sudo dpkg -i buscador-de-libros-sr-momo-5000_1.0.0_all.deb
buscador-de-libros-sr-momo-5000
```

Si faltara dalguna dependencia:

```bash
sudo apt-get install -f
```

### Opción B: dende'l ZIP

```bash
unzip buscador-de-libros-sr-momo-5000-linux-x64.zip
cd buscador-de-libros-sr-momo-5000-linux-x64
./buscador-de-libros-sr-momo-5000
```

### Opción C: dende'l códigu

```bash
python3 "linux/buscador de libros del sr momo 5000.py"
```

## Usu en Windows

### Opción A: ejecutable

1. Descarga `buscador-de-libros-sr-momo-5000-windows-x64.zip`.
2. Descomprímelu.
3. Executa **`Buscador de Libros del Sr Momo 5000.exe`**.

Nun fai falta instalar .NET: l'ejecutable ye autoconteníu.

### Opción B: dende'l códigu

```bat
cd windows
dotnet run --project BuscadorLibrosSrMomo5000\BuscadorLibrosSrMomo5000.csproj
```

O usa'l llanzador `windows\Buscador de Libros del Sr Momo 5000.cmd`.

## Exemplos d'usu

```bash
# Mou interactivu
python3 "linux/buscador de libros del sr momo 5000.py"

# Buscar y llistar resultaos
python3 "linux/buscador de libros del sr momo 5000.py" -q "ministerio"

# Buscar, escoyer el primer resultáu y guardar PDF, DOCX y ODT
python3 "linux/buscador de libros del sr momo 5000.py" \
  -q "ministerio" -s 1 -f all

# Buscar por ISBN y abrir l'enllaz de compra
python3 "linux/buscador de libros del sr momo 5000.py" \
  -q "9791387817220" -s 1 --buy

# Guetar el llibru n'otres llibreríes online
python3 "linux/buscador de libros del sr momo 5000.py" \
  -q "ministerio" -s 1 --stores

# Guardar nuna carpeta concreta
python3 "linux/buscador de libros del sr momo 5000.py" \
  -q "momo" -s 2 -f pdf -o ~/Documentos/mis_fichas
```

En Windows, sustituye'l comandu pol `.exe`:

```bat
"Buscador de Libros del Sr Momo 5000.exe" -q "ministerio" -s 1 -f all
```

### Opciones

| Opción | Descripción |
| --- | --- |
| `-q`, `--query TESTU` | Pallabra, títulu, autoría o ISBN |
| `-f`, `--format FORMATU` | `pdf`, `docx`, `odt` o `all` |
| `-s`, `--select N` | Númberu de resultáu (1, 2, 3...) |
| `-o`, `--output CARPETA` | Carpeta de salida (por defeutu `documentos`) |
| `--limit N` | Máximu de resultaos (por defeutu 20) |
| `--buy` | Abre l'enllaz de compra del llibru |
| `--stores`, `--tiendas` | Gueta el llibru n'otres llibreríes online |
| `--no-check` | Con `--stores`, amuesa los enllaces ensin comprobar disponibilidad |
| `--refresh` | Ignora la caché y vuelve descargar el catálogu |
| `--selftest` | Comprueba documentos y conexón cola web |
| `--version` | Amuesa la versión |
| `-h`, `--help` | Amuesa l'ayuda |

## Formatos de salida

Los trés formatos xenerense con códigu propiu, ensin depender de LibreOffice,
Microsoft Word nin biblioteques esternes:

- **PDF 1.4**: A4, fontes Helvetica, testu con acentos y saltos de páxina.
- **DOCX**: OOXML válidu, estilos, hiperenllaz de compra y metadatos.
- **ODT**: OpenDocument Text 1.2, `mimetype` ensin comprimir y estilos.

Los ficheros guárdense na carpeta `documentos` por defeutu, con un nome seguru
deriváu del títulu.

## Cómo funciona

1. Descarga `https://www.mrmomo.es/catalogo`.
2. Estrai la llista de llibros que la web inclúi nel so payload de Next.js.
3. Busca localmente por títulu, autoría, coleición, clasificación, ISBN y añu.
4. Al escoyer un llibru, descarga la so páxina `/libros/<slug>` y estrai la ficha.
5. Xenera'l documentu nel formatu escoyíu.
6. Pa mercar, abre l'enllaz oficial que apaez na ficha
   (`https://libros.cc/...`). El menú y `--stores` permiten amás consultar el
   ISBN n'otres llibreríes online y abrir la que prefieras.

Nun s'usa nenguna API privada, nin cookies, nin iniciu de sesión. El catálogu
cachease 6 hores en:

- Linux: `~/.cache/buscador-momo5000/catalogo.json`
- Windows: `%LOCALAPPDATA%\buscador-momo5000\catalogo.json`

## Compilar y verificar

### Linux

```bash
# Pruebes unitaries (sin rede)
python3 -m unittest discover -s tests -v

# Pruebes unitaries + catálogu real
MOMO_LIVE=1 python3 -m unittest discover -s tests -v

# Autocomprobación del programa
python3 "linux/buscador de libros del sr momo 5000.py" --selftest
```

### .NET

```bash
dotnet build -c Release windows/BuscadorLibrosSrMomo5000/BuscadorLibrosSrMomo5000.csproj
dotnet run -c Release --project windows/BuscadorLibrosSrMomo5000/BuscadorLibrosSrMomo5000.csproj -- --selftest
```

### Ejecutable de Windows dende Linux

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

- Pruebes unitaries de Python.
- Autocomprobación de Python.
- Gueta real y esportación PDF/DOCX/ODT.
- Apertura de DOCX/ODT con LibreOffice (si ta instaláu).
- Compilación y autocomprobación de .NET.
- Publicación del `.exe` de Windows y execución con Wine (si ta instaláu).

### Crear la release

```bash
./packaging/build-release.sh
```

Xenera en `dist/` los ZIP de Linux y Windows, el `.deb` y los ficheros de
verificación.

## Espeyu GitHub ↔ GitLab

El proyeutu publicase en:

- GitHub: <https://github.com/BENDER35/buscador-de-libros-del-sr-momo-5000>
- GitLab: <https://gitlab.com/BENDER_5000/buscador-de-libros-del-sr-momo-5000>

L'espeyu ye **automáticu y bidireccional**:

- **GitHub → GitLab**: `.github/workflows/mirror-to-gitlab.yml` sincroniza en
  cada push y tamién cada 10 minutos, por si hai cambios fechos en GitLab.
- **GitLab → GitHub**: el **push mirror nativu de GitLab** (Settings →
  Repository → Mirroring repositories) empuxa cada cambiu a GitHub ensin gastar
  minutos de CI.
- Como respaldu, `.gitlab-ci.yml` pue sincronizar GitLab → GitHub de forma
  manual con `RUN_GITLAB_CI=1` si'l push mirror nun tuviera disponible.
- Los dos llaos comparan el SHA enantes d'empuxar, asina que un push d'espeyu
  que nun aporta cambios termina ensin bucle.
- Si les rames diverxen, el fluxu de GitHub crea un merge y sincroniza los dos
  llaos.

Pa que funcione, el repositoriu de GitHub necesita'l secretu `GITLAB_TOKEN`, el
push mirror de GitLab necesita un token de GitHub con permisu d'escritura y el
proyeutu de GitLab necesita la variable opcional `GITHUB_TOKEN` pal respaldu
por CI.

## Estructura del proyeutu

```text
buscador-de-libros-del-sr-momo-5000/
├── linux/
│   ├── buscador de libros del sr momo 5000.py   # versión Linux (Python)
│   └── buscador de libros del sr momo 5000      # llanzador
├── windows/
│   ├── Buscador de Libros del Sr Momo 5000.cmd  # llanzador de desenvolvimientu
│   └── BuscadorLibrosSrMomo5000/                # proyeutu .NET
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
│   ├── index.html                               # páxina de GitHub Pages
│   ├── assets/                                  # CSS ya imáxenes de la páxina
│   └── verification.md
├── CHANGELOG.md
├── README.md
├── README.en.md
├── README.ast.md
└── LICENSE
```

## Solución de problemes

### “Nun se pudo cargar el catálogu”

Comprueba la conexón y que `https://www.mrmomo.es/catalogo` respuende. Si la
web cambia la so estructura, executa `--selftest` y revisa'l fallu. Como
respaldu úsase la última caché llocal.

### “Nun s'alcontraron llibros”

Prueba con una pallabra más curtia, ensin acentos, o col ISBN. La gueta
inclúi títulu, autoría, coleición, clasificación, ISBN y añu.

### El PDF amuesa dalgún caráuter raru

El PDF usa la codificación WinAnsi (fontes Helvetica). Los caráuteres
habituales del español y la mayoría de signos tipográficos caltiénense; los
emoji y símbolos exóticos sustituyense por `?`.

### L'enllaz de compra nun s'abre

El programa abre'l navegador del sistema. Si tas nun servidor ensin contorna
gráfica, copia l'enllaz que s'amuesa en pantalla.

### Windows SmartScreen

El `.exe` nun ta firmáu digitalmente. Si SmartScreen amuesa un avisu, usa
“Más información → Executar de toes formes” solo si confíes nel ficheru y
verificasti'l so orixe.

### L'espeyu nun sincroniza

Revisa que los secretos `GITLAB_TOKEN` y `GITHUB_TOKEN` esisten y tienen
permisos d'escritura. Llanza manualmente el workflow “Mirror GitHub ↔ GitLab”
dende la pestaña Actions.

## Avisu llegal

Esti proyeutu ye una ferramienta **non oficial** y nun ta afiliáu a Mr. Momo
nin a Lantia Publishing. Los datos, portades, marques y conteníos pertenecen a
los sos respeutivos titulares.

- La información obtiénse de páxines públiques.
- Les compres realícense nes webs enllazaes (`libros.cc` y llibreríes
  collaboradores). Precios y disponibilidad pueden variar; confírmalos na
  tienda enantes de mercar.
- El programa nun reproduz el conteníu de los llibros.
- Nun se debe usar pa estrayer datos de forma masiva nin pa sobrecargar la
  web. El catálogu cachease y les peticiones son normales de navegación.

Si yes titular de derechos y quies que se retire dalgún conteníu, abre un
issue nel repositoriu.

## Llicencia

MIT. Consulta [LICENSE](LICENSE).

Fecho con cariñu por **BENDER35**.
