# Historial de cambios

## 1.1.0 — 2026-12-07

### Añadido

- Página web del proyecto con GitHub Pages, con descargas, características,
  ejemplos de uso y enlaces a la documentación en los tres idiomas.
- Búsqueda del libro en **9 librerías online** además de `libros.cc`: Todos tus
  libros, Agapea, Casa del Libro, Iberlibro, Amazon, FNAC, El Corte Inglés y
  Google Books. Incluye comprobación de disponibilidad, nueva opción
  `--stores` (alias `--tiendas`), `--no-check` y una opción en el menú
  interactivo para abrir la tienda elegida.

### Verificado

- Pruebas unitarias e integración real en Python.
- Comprobación de las 9 librerías con el ISBN `9791387817220`.
- Compilación, autocomprobación y ejecución del `.exe` con Wine.
- Paquete `.deb` extraído y comprobado con `--version`.

## 1.0.0 — 2026-12-06

Primera versión estable.

### Añadido

- Búsqueda en el catálogo público de [Mr. Momo](https://www.mrmomo.es) por
  palabra, título, autoría, colección, clasificación, ISBN y año.
- Búsqueda sin acentos y sin distinguir mayúsculas.
- Ficha detallada de cada libro: autoría, colección, clasificación, año,
  páginas, encuadernación, tamaño, ISBN, precio, reseña y sinopsis.
- Exportación de fichas a **PDF**, **DOCX** y **ODT** sin dependencias
  externas.
- Apertura del enlace de compra oficial de `libros.cc`.
- Versión **Linux** en Python 3 (solo biblioteca estándar).
- Versión **Windows** en **.NET 10**, publicada como ejecutable autocontenido
  de 64 bits.
- Modo interactivo y modo por argumentos de línea de comandos.
- Caché local del catálogo durante 6 horas.
- Autocomprobación integrada (`--selftest`).
- Pruebas unitarias y de integración real contra la web.
- Paquete Debian `.deb` para Linux.
- README en español, inglés y bable/asturiano.
- Mirror automático bidireccional entre GitHub y GitLab.

### Verificado

- Python 3.15 en Linux.
- .NET SDK 10.0.115 en Linux y ejecutable `win-x64` probado con Wine.
- PDF validado con `pdfinfo` y `pdftotext`.
- DOCX y ODT validados con LibreOffice.
- Paquete `.deb` extraído y comprobado.
- Sincronización GitHub → GitLab y GitLab → GitHub.
