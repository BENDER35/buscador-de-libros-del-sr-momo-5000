# Verificación

Este documento recoge las comprobaciones realizadas sobre la versión 1.1.0 y
su página web.

## Entorno

- Linux: Ubuntu 26.04, Python 3.15.2, .NET SDK 10.0.115, Wine disponible.
- Navegador/HTTP: acceso a `https://www.mrmomo.es`.
- LibreOffice y `pdfinfo`/`pdftotext` disponibles para validar documentos.

## Versión Linux (Python)

```text
$ python3 "linux/buscador de libros del sr momo 5000.py" --selftest
AUTOCOMPROBACIÓN: OK (documentos PDF/DOCX/ODT y web de Mr. Momo)
```

```text
$ MOMO_LIVE=1 python3 -m unittest discover -s tests -v
Ran 14 tests ... OK
```

Comprobaciones:

- Catálogo real: 1.102 libros.
- Búsqueda `ministerio`: devuelve *El ministerio de los libros*.
- Ficha real: ISBN `9791387817220`, precio `21,95 €`, enlace de compra
  `https://libros.cc/El-ministerio-de-libros.htm?isbn=9791387817220`.
- PDF: cabecera `%PDF-1.4`, A4, texto extraíble.
- PDF largo: 6 páginas.
- DOCX: abierto y convertido con LibreOffice.
- ODT: `mimetype` como primera entrada sin comprimir, abierto con LibreOffice.
- Librerías: 9 enlaces generados por ISBN y clasificación correcta con
  respuestas HTTP simuladas (`found`, `not_found`, `manual`, `link`).

### Librerías online

Búsqueda real con el ISBN `9791387817220` (`--stores`):

- **Encontrado**: Libros.cc, Todos tus libros, Agapea y Amazon.es.
- **Sin resultados**: Iberlibro.
- **Comprobar en la web**: Casa del Libro, FNAC, El Corte Inglés y Google
  Books (requieren JavaScript o bloquean peticiones automáticas con HTTP 403).
- `--stores --no-check` devuelve los 9 enlaces sin lanzar peticiones de red.

## Versión Windows (.NET 10)

```text
$ dotnet build -c Release windows/BuscadorLibrosSrMomo5000/BuscadorLibrosSrMomo5000.csproj
Compilación correcta. 0 errores.

$ dotnet run -c Release --no-build --project ... -- --selftest
AUTOCOMPROBACIÓN: OK (documentos PDF/DOCX/ODT y web de Mr. Momo)
```

Publicación y ejecución real del `.exe` con Wine:

```text
$ dotnet publish -c Release -r win-x64 --self-contained true ...
$ wine "Buscador de Libros del Sr Momo 5000.exe" --version
Buscador de Libros del Sr. Momo 5000 1.1.0

$ wine "Buscador de Libros del Sr Momo 5000.exe" --selftest
AUTOCOMPROBACIÓN: OK (documentos PDF/DOCX/ODT y web de Mr. Momo)
```

También se generaron PDF, DOCX y ODT desde el `.exe` de Windows bajo Wine y se
validaron con `pdfinfo`, `pdftotext` y LibreOffice.

## Paquete .deb

```text
$ dpkg-deb --info dist/buscador-de-libros-sr-momo-5000_1.1.0_all.deb
 Package: buscador-de-libros-sr-momo-5000
 Version: 1.1.0
 Architecture: all
 Depends: python3 (>= 3.10)
```

El paquete se extrae con `dpkg-deb -x` y el script incluido responde a
`--version` correctamente.

## Mirror

- GitHub: `https://github.com/BENDER35/buscador-de-libros-del-sr-momo-5000`
- GitLab: `https://gitlab.com/BENDER_5000/buscador-de-libros-del-sr-momo-5000`

Se verificó la sincronización en ambos sentidos:

1. **GitHub → GitLab**: un push a `main` en GitHub ejecutó
   `.github/workflows/mirror-to-gitlab.yml` y el SHA de GitLab pasó a ser el
   mismo que el de GitHub.
2. **GitLab → GitHub**: se creó un commit directamente en GitLab (`2177e2b`,
   `Añade historial de cambios de la versión 1.0.0`). El push mirror nativo de
   GitLab lo envió a GitHub automáticamente sin intervención manual; la
   comprobación del SHA de `main` devolvió el mismo valor en ambos lados.

El flujo de GitHub también puede recuperar cambios de GitLab en su ejecución
programada (`schedule`, cada 10 minutos) como respaldo. El push mirror de
GitLab se ejecuta en cada push y, además, revisa el repositorio cada 5 minutos.

Prueba realizada: 2026-12-06, con un commit creado en GitLab y sincronizado a
GitHub por el push mirror nativo en menos de 5 minutos.

## Página web (GitHub Pages)

- URL: <https://bender35.github.io/buscador-de-libros-del-sr-momo-5000/>
- Origen: rama `main`, carpeta `/docs`, compilación legacy de GitHub Pages.
- Commit desplegado: `main` con la versión 1.1.0.
- Estado del despliegue: `built`, sin errores.

Comprobaciones con Chrome headless y Playwright sobre la web publicada:

- Escritorio (1440×900) y móvil (390×844): respuesta HTTP 200 en la página,
  la hoja de estilos, el favicon y la tarjeta social.
- Sin errores de consola, sin peticiones fallidas y sin respuestas HTTP ≥ 400.
- Sin desbordamiento horizontal en ninguno de los dos tamaños.
- Un solo `h1`, 6 tarjetas de características, 3 descargas y 3 idiomas.
- CSS cargado y anclas internas (`#caracteristicas`, `#formatos`, `#descargas`,
  `#idiomas`) operativas.
- Enlaces externos de descarga, releases, READMEs y licencia devuelven HTTP 200.
- La página incluye `<meta>` Open Graph/Twitter, `favicon.svg`, tarjeta social
  `social-card.png` (1200×630) y `.nojekyll`.

El repositorio de GitHub muestra la página como *homepage* del proyecto y los
tres README enlazan a ella.
