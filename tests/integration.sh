#!/usr/bin/env bash
# Comprobación completa de las versiones Linux y Windows.
# Uso: ./tests/integration.sh [--skip-wine]
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$ROOT"
TMP="$(mktemp -d "${TMPDIR:-/tmp}/momo5000-integration.XXXXXX")"
trap 'rm -rf "$TMP"' EXIT
SKIP_WINE=0
if [[ "${1:-}" == "--skip-wine" ]]; then
  SKIP_WINE=1
fi

echo "== Python: pruebas unitarias =="
MOMO_LIVE=1 python3 -m unittest discover -s tests -v

echo "== Python: autocomprobación =="
python3 "linux/buscador de libros del sr momo 5000.py" --selftest

echo "== Python: búsqueda real y exportación =="
python3 "linux/buscador de libros del sr momo 5000.py" \
  -q "ministerio" -s 1 -f all -o "$TMP/python" >/dev/null
for ext in pdf docx odt; do
  test -s "$TMP/python/El_ministerio_de_los_libros.$ext"
done

if command -v pdfinfo >/dev/null 2>&1; then
  pages="$(pdfinfo "$TMP/python/El_ministerio_de_los_libros.pdf" | awk '/^Pages:/ {print $2}')"
  [[ "$pages" -ge 1 ]] || { echo "PDF sin páginas" >&2; exit 1; }
fi
if command -v pdftotext >/dev/null 2>&1; then
  pdftotext "$TMP/python/El_ministerio_de_los_libros.pdf" - \
    | grep -q "El ministerio de los libros"
fi
if command -v libreoffice >/dev/null 2>&1; then
  mkdir -p "$TMP/lo-docx" "$TMP/lo-odt"
  libreoffice --headless --convert-to pdf --outdir "$TMP/lo-docx" \
    "$TMP/python/El_ministerio_de_los_libros.docx" >/dev/null 2>&1
  libreoffice --headless --convert-to pdf --outdir "$TMP/lo-odt" \
    "$TMP/python/El_ministerio_de_los_libros.odt" >/dev/null 2>&1
  pdftotext "$TMP/lo-docx/El_ministerio_de_los_libros.pdf" - \
    | grep -q "El ministerio de los libros"
  pdftotext "$TMP/lo-odt/El_ministerio_de_los_libros.pdf" - \
    | grep -q "El ministerio de los libros"
fi

echo "== .NET: compilación y autocomprobación =="
dotnet build -c Release "windows/BuscadorLibrosSrMomo5000/BuscadorLibrosSrMomo5000.csproj"
dotnet run -c Release --no-build --project "windows/BuscadorLibrosSrMomo5000/BuscadorLibrosSrMomo5000.csproj" -- --selftest

echo "== .NET: búsqueda real y exportación =="
dotnet run -c Release --no-build --project "windows/BuscadorLibrosSrMomo5000/BuscadorLibrosSrMomo5000.csproj" -- \
  -q "ministerio" -s 1 -f all -o "$TMP/dotnet" >/dev/null
for ext in pdf docx odt; do
  test -s "$TMP/dotnet/El_ministerio_de_los_libros.$ext"
done

if [[ "$SKIP_WINE" -eq 0 ]] && command -v wine >/dev/null 2>&1; then
  echo "== Windows: publicación y prueba con Wine =="
  dotnet publish -c Release -r win-x64 --self-contained true \
    -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true \
    -p:EnableCompressionInSingleFile=true \
    -o "$TMP/win" "windows/BuscadorLibrosSrMomo5000/BuscadorLibrosSrMomo5000.csproj" >/dev/null
  WINEDEBUG=-all wine "$TMP/win/Buscador de Libros del Sr Momo 5000.exe" --selftest
  mkdir -p "$TMP/wine-out"
  WINEDEBUG=-all wine "$TMP/win/Buscador de Libros del Sr Momo 5000.exe" \
    -q "ministerio" -s 1 -f all -o "$(winepath -w "$TMP/wine-out")" >/dev/null
  for ext in pdf docx odt; do
    test -s "$TMP/wine-out/El_ministerio_de_los_libros.$ext"
  done
fi

echo "INTEGRACIÓN: OK"
