#!/usr/bin/env bash
# Genera los artefactos de release: ZIP de Linux, ZIP de Windows y paquete .deb.
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$ROOT"
VERSION="${VERSION:-1.1.0}"
DIST="$ROOT/dist"
BUILD="$ROOT/build/release"
LINUX_NAME="buscador-de-libros-sr-momo-5000-linux-x64"
WINDOWS_NAME="buscador-de-libros-sr-momo-5000-windows-x64"
DEB_NAME="buscador-de-libros-sr-momo-5000_${VERSION}_all"

rm -rf "$BUILD"
mkdir -p "$DIST" "$BUILD/linux" "$BUILD/windows" "$BUILD/deb/$DEB_NAME"

echo "== Comprobaciones previas =="
python3 "linux/buscador de libros del sr momo 5000.py" --selftest
dotnet run -c Release --project "windows/BuscadorLibrosSrMomo5000/BuscadorLibrosSrMomo5000.csproj" -- --selftest

echo "== ZIP de Linux =="
cp "linux/buscador de libros del sr momo 5000.py" "$BUILD/linux/"
cp "linux/buscador de libros del sr momo 5000" "$BUILD/linux/buscador-de-libros-sr-momo-5000"
chmod +x "$BUILD/linux/buscador-de-libros-sr-momo-5000" \
  "$BUILD/linux/buscador de libros del sr momo 5000.py"
cp README.md README.en.md README.ast.md CHANGELOG.md LICENSE "$BUILD/linux/"
(
  cd "$BUILD/linux"
  zip -qr "$DIST/$LINUX_NAME.zip" .
)

echo "== Ejecutable de Windows =="
dotnet publish -c Release -r win-x64 --self-contained true \
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true \
  -p:EnableCompressionInSingleFile=true \
  -o "$BUILD/windows" "windows/BuscadorLibrosSrMomo5000/BuscadorLibrosSrMomo5000.csproj"
cp README.md README.en.md README.ast.md CHANGELOG.md LICENSE "$BUILD/windows/"
(
  cd "$BUILD/windows"
  zip -qr "$DIST/$WINDOWS_NAME.zip" .
)

echo "== Paquete .deb =="
PKG="$BUILD/deb/$DEB_NAME"
install -d "$PKG/DEBIAN" \
  "$PKG/usr/bin" \
  "$PKG/usr/share/buscador-de-libros-sr-momo-5000" \
  "$PKG/usr/share/doc/buscador-de-libros-sr-momo-5000" \
  "$PKG/usr/share/applications"

cp "linux/buscador de libros del sr momo 5000.py" \
  "$PKG/usr/share/buscador-de-libros-sr-momo-5000/buscador de libros del sr momo 5000.py"
cat > "$PKG/usr/bin/buscador-de-libros-sr-momo-5000" <<'EOF'
#!/bin/sh
exec python3 "/usr/share/buscador-de-libros-sr-momo-5000/buscador de libros del sr momo 5000.py" "$@"
EOF
chmod +x "$PKG/usr/bin/buscador-de-libros-sr-momo-5000"
cp README.md README.en.md README.ast.md CHANGELOG.md LICENSE \
  "$PKG/usr/share/doc/buscador-de-libros-sr-momo-5000/"

cat > "$PKG/usr/share/applications/buscador-de-libros-sr-momo-5000.desktop" <<'EOF'
[Desktop Entry]
Type=Application
Name=Buscador de Libros del Sr. Momo 5000
Comment=Busca libros en mrmomo.es, guarda fichas y busca dónde comprarlos
Exec=buscador-de-libros-sr-momo-5000
Terminal=true
Categories=Office;
Keywords=libros;mrmomo;pdf;docx;odt;
EOF

cat > "$PKG/DEBIAN/control" <<EOF
Package: buscador-de-libros-sr-momo-5000
Version: $VERSION
Section: utils
Priority: optional
Architecture: all
Depends: python3 (>= 3.10)
Maintainer: BENDER35 <bender35@users.noreply.github.com>
Homepage: https://github.com/BENDER35/buscador-de-libros-del-sr-momo-5000
Description: Buscador de libros del Sr. Momo 5000
 Busca en el catálogo público de mrmomo.es, guarda la ficha del libro en
 PDF, DOCX u ODT y compara dónde comprarlo en las principales librerías
 online. Incluye una versión Linux en Python y una versión Windows en .NET.
EOF

dpkg-deb --build --root-owner-group "$PKG" "$DIST/$DEB_NAME.deb"
dpkg-deb --info "$DIST/$DEB_NAME.deb" >/dev/null

echo "== Comprobación del .deb extraído =="
EXTRACT="$BUILD/deb/extract"
dpkg-deb -x "$DIST/$DEB_NAME.deb" "$EXTRACT"
python3 "$EXTRACT/usr/share/buscador-de-libros-sr-momo-5000/buscador de libros del sr momo 5000.py" --version

echo "== Sumas SHA-256 =="
(
  cd "$DIST"
  sha256sum "$LINUX_NAME.zip" "$WINDOWS_NAME.zip" "$DEB_NAME.deb" > SHA256SUMS
  cat SHA256SUMS
)

echo
echo "Artefactos generados en $DIST:"
ls -lh "$DIST"
