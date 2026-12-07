# Buscador de Libros del Sr. Momo 5000

**Search for a book on [www.mrmomo.es](https://www.mrmomo.es), save its record as PDF, DOCX or ODT, and buy the book directly from the website.**

[Español](README.md) · [English](README.en.md) · [Bable](README.ast.md)

**Project page:** <https://bender35.github.io/buscador-de-libros-del-sr-momo-5000/>

---

## Table of contents

- [What it does](#what-it-does)
- [Features](#features)
- [Requirements](#requirements)
- [Download](#download)
- [Linux usage](#linux-usage)
- [Windows usage](#windows-usage)
- [Examples](#examples)
- [Output formats](#output-formats)
- [How it works](#how-it-works)
- [Build and verify](#build-and-verify)
- [GitHub ↔ GitLab mirror](#github--gitlab-mirror)
- [Project layout](#project-layout)
- [Troubleshooting](#troubleshooting)
- [Legal notice](#legal-notice)
- [License](#license)

## What it does

The program downloads Mr. Momo's public catalogue, searches by word, title,
author or ISBN, and shows the selected book record. From the menu you can:

1. Save the record as **PDF**.
2. Save the record as **DOCX**.
3. Save the record as **ODT**.
4. Save all three formats at once.
5. **Buy the book**: open the official `libros.cc` purchase link.
6. **Search more bookshops**: check where the book is available at Todos tus
   libros, Agapea, Casa del Libro, Iberlibro, Amazon, FNAC, El Corte Inglés and
   Google Books, and open your preferred shop.

The saved record contains title, authors, collection, classification, year,
pages, binding, size, ISBN, price, synopsis, links and generation date. It does
not reproduce the book content: it is an information sheet.

## Features

- Search across more than **1,100 titles** in the Mr. Momo catalogue.
- **Accent-insensitive and case-insensitive** search.
- Search by **ISBN** and author.
- Detailed record fetched from the book page.
- **PDF, DOCX and ODT** export with no external dependencies.
- Official purchase link opened in the browser.
- Search across **9 online bookshops** by ISBN (or title and author when
  missing), with availability checks and one-click opening.
- Local catalogue cache for 6 hours to avoid hammering the website.
- **Linux** version in Python 3 (standard library only).
- **Windows** version in **.NET 10** (self-contained executable).
- Built-in self-test: `--selftest`.
- Unit tests and real integration tests against the website.
- Automatic bidirectional mirror between GitHub and GitLab.

## Requirements

### Linux

- Python **3.10 or newer** (tested with Python 3.15).
- Nothing else: the program only uses the standard library.
- Optional: `libreoffice` to visually check DOCX/ODT, and `wine` only to test
  the Windows executable from Linux.

### Windows

- Windows 10/11 64-bit.
- The **self-contained .exe** does not require .NET to be installed.
- To build from source: **.NET SDK 10**.
- For the development launcher: .NET SDK 10.

## Download

Get the latest release from:

- GitHub: <https://github.com/BENDER35/buscador-de-libros-del-sr-momo-5000/releases/latest>
- GitLab: <https://gitlab.com/BENDER_5000/buscador-de-libros-del-sr-momo-5000/-/releases>

Published files:

| File | Contents |
| --- | --- |
| `buscador-de-libros-sr-momo-5000-linux-x64.zip` | Linux script, launcher, README and license |
| `buscador-de-libros-sr-momo-5000-windows-x64.zip` | Self-contained Windows executable, README and license |
| `buscador-de-libros-sr-momo-5000_1.1.0_all.deb` | Debian/Ubuntu package with the Linux version |

## Linux usage

### Option A: .deb package

```bash
sudo dpkg -i buscador-de-libros-sr-momo-5000_1.1.0_all.deb
buscador-de-libros-sr-momo-5000
```

If a dependency is missing:

```bash
sudo apt-get install -f
```

### Option B: ZIP package

```bash
unzip buscador-de-libros-sr-momo-5000-linux-x64.zip
cd buscador-de-libros-sr-momo-5000-linux-x64
./buscador-de-libros-sr-momo-5000
```

### Option C: from source

```bash
python3 "linux/buscador de libros del sr momo 5000.py"
```

## Windows usage

### Option A: executable

1. Download `buscador-de-libros-sr-momo-5000-windows-x64.zip`.
2. Extract it.
3. Run **`Buscador de Libros del Sr Momo 5000.exe`**.

No .NET installation is required: the executable is self-contained.

### Option B: from source

```bat
cd windows
dotnet run --project BuscadorLibrosSrMomo5000\BuscadorLibrosSrMomo5000.csproj
```

Or use `windows\Buscador de Libros del Sr Momo 5000.cmd`.

## Examples

```bash
# Interactive mode
python3 "linux/buscador de libros del sr momo 5000.py"

# Search and list results
python3 "linux/buscador de libros del sr momo 5000.py" -q "ministerio"

# Search, pick the first result and save PDF, DOCX and ODT
python3 "linux/buscador de libros del sr momo 5000.py" \
  -q "ministerio" -s 1 -f all

# Search by ISBN and open the purchase link
python3 "linux/buscador de libros del sr momo 5000.py" \
  -q "9791387817220" -s 1 --buy

# Search the book in other online bookshops
python3 "linux/buscador de libros del sr momo 5000.py" \
  -q "ministerio" -s 1 --stores

# Save into a specific folder
python3 "linux/buscador de libros del sr momo 5000.py" \
  -q "momo" -s 2 -f pdf -o ~/Documents/book_records
```

On Windows, use the `.exe` instead:

```bat
"Buscador de Libros del Sr Momo 5000.exe" -q "ministerio" -s 1 -f all
```

### Options

| Option | Description |
| --- | --- |
| `-q`, `--query TEXT` | Word, title, author or ISBN |
| `-f`, `--format FORMAT` | `pdf`, `docx`, `odt` or `all` |
| `-s`, `--select N` | Result number (1, 2, 3...) |
| `-o`, `--output FOLDER` | Output folder (default `documentos`) |
| `--limit N` | Maximum results (default 20) |
| `--buy` | Open the book purchase link |
| `--stores`, `--tiendas` | Search the book in other online bookshops |
| `--no-check` | With `--stores`, list links without checking availability |
| `--refresh` | Ignore the cache and download the catalogue again |
| `--selftest` | Check documents and website connectivity |
| `--version` | Show the version |
| `-h`, `--help` | Show help |

## Output formats

All three formats are generated by our own code, without LibreOffice,
Microsoft Word or external libraries:

- **PDF 1.4**: A4, Helvetica fonts, accented text and page breaks.
- **DOCX**: valid OOXML, styles, purchase hyperlink and metadata.
- **ODT**: OpenDocument Text 1.2, uncompressed `mimetype` and styles.

Files are saved in the `documentos` folder by default, using a safe filename
derived from the title.

## How it works

1. Download `https://www.mrmomo.es/catalogo`.
2. Extract the book list embedded in the Next.js payload.
3. Search locally by title, authors, collection, classification, ISBN and year.
4. When a book is selected, download its `/libros/<slug>` page and parse it.
5. Generate the document in the chosen format.
6. To buy, open the official link found on the page (`https://libros.cc/...`).
   The menu and `--stores` can also look up the ISBN in other online bookshops
   and open the one you prefer.

No private API, cookies or login are used. The catalogue is cached for 6 hours
at:

- Linux: `~/.cache/buscador-momo5000/catalogo.json`
- Windows: `%LOCALAPPDATA%\buscador-momo5000\catalogo.json`

## Build and verify

### Linux

```bash
# Unit tests (offline)
python3 -m unittest discover -s tests -v

# Unit tests + live catalogue
MOMO_LIVE=1 python3 -m unittest discover -s tests -v

# Program self-test
python3 "linux/buscador de libros del sr momo 5000.py" --selftest
```

### .NET

```bash
dotnet build -c Release windows/BuscadorLibrosSrMomo5000/BuscadorLibrosSrMomo5000.csproj
dotnet run -c Release --project windows/BuscadorLibrosSrMomo5000/BuscadorLibrosSrMomo5000.csproj -- --selftest
```

### Windows executable from Linux

```bash
dotnet publish -c Release -r win-x64 --self-contained true \
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true \
  -p:EnableCompressionInSingleFile=true \
  -o dist/windows windows/BuscadorLibrosSrMomo5000/BuscadorLibrosSrMomo5000.csproj

wine "dist/windows/Buscador de Libros del Sr Momo 5000.exe" --selftest
```

### Full verification

```bash
./tests/integration.sh
```

The script checks:

- Python unit tests.
- Python self-test.
- Real search and PDF/DOCX/ODT export.
- DOCX/ODT opening with LibreOffice (if installed).
- .NET build and self-test.
- Windows `.exe` publication and execution with Wine (if installed).

### Create the release

```bash
./packaging/build-release.sh
```

It creates the Linux and Windows ZIPs, the `.deb` and verification files in
`dist/`.

## GitHub ↔ GitLab mirror

The project is published at:

- GitHub: <https://github.com/BENDER35/buscador-de-libros-del-sr-momo-5000>
- GitLab: <https://gitlab.com/BENDER_5000/buscador-de-libros-del-sr-momo-5000>

The mirror is **automatic and bidirectional**:

- **GitHub → GitLab**: `.github/workflows/mirror-to-gitlab.yml` syncs on every
  push and every 10 minutes, in case changes were made on GitLab.
- **GitLab → GitHub**: GitLab's **native push mirror** (Settings → Repository →
  Mirroring repositories) pushes every change to GitHub without spending CI
  minutes.
- As a fallback, `.gitlab-ci.yml` can sync GitLab → GitHub manually with
  `RUN_GITLAB_CI=1` if the push mirror is unavailable.
- Both sides compare the SHA before pushing, so a mirror push with no changes
  ends without looping.
- If branches diverge, the GitHub workflow creates a merge and syncs both sides.

For this to work, the GitHub repository needs the `GITLAB_TOKEN` secret, the
GitLab push mirror needs a GitHub token with write access, and the GitLab
project needs the optional `GITHUB_TOKEN` variable for the CI fallback.

## Project layout

```text
buscador-de-libros-del-sr-momo-5000/
├── linux/
│   ├── buscador de libros del sr momo 5000.py   # Linux version (Python)
│   └── buscador de libros del sr momo 5000      # launcher
├── windows/
│   ├── Buscador de Libros del Sr Momo 5000.cmd  # development launcher
│   └── BuscadorLibrosSrMomo5000/                # .NET project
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
│   ├── index.html                               # GitHub Pages site
│   ├── assets/                                  # page CSS and images
│   └── verification.md
├── CHANGELOG.md
├── README.md
├── README.en.md
├── README.ast.md
└── LICENSE
```

## Troubleshooting

### "Could not load the catalogue"

Check your connection and that `https://www.mrmomo.es/catalogo` responds. If the
website changes its structure, run `--selftest` and read the error. The last
local cache is used as a fallback.

### "No books found"

Try a shorter word, without accents, or use the ISBN. Search covers title,
authors, collection, classification, ISBN and year.

### The PDF shows an odd character

The PDF uses WinAnsi encoding (Helvetica fonts). Common Spanish characters and
most typographic symbols are preserved; emoji and exotic symbols become `?`.

### The purchase link does not open

The program opens the system browser. On a server without a graphical
environment, copy the link shown on screen.

### Windows SmartScreen

The `.exe` is not digitally signed. If SmartScreen warns you, use "More info →
Run anyway" only if you trust the file and have verified its origin.

### The mirror does not sync

Check that the `GITLAB_TOKEN` and `GITHUB_TOKEN` secrets exist and have write
permissions. Manually run the "Mirror GitHub ↔ GitLab" workflow from the
Actions tab.

## Legal notice

This project is an **unofficial** tool and is not affiliated with Mr. Momo or
Lantia Publishing. Data, covers, trademarks and contents belong to their
respective owners.

- Information is obtained from public pages.
- Purchases are made on the linked websites (`libros.cc` and partner
  bookshops). Prices and availability may change; confirm them at the shop
  before buying.
- The program does not reproduce book content.
- Do not use it for mass data extraction or to overload the website. The
  catalogue is cached and requests look like normal browsing.

If you are a rights holder and want some content removed, open an issue in the
repository.

## License

MIT. See [LICENSE](LICENSE).

Made with care by **BENDER35**.
