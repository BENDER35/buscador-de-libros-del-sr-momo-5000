#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
Buscador de Libros del Sr. Momo 5000
=====================================

Busca libros en el catálogo público de https://www.mrmomo.es, muestra su
ficha, permite guardarla en PDF, DOCX u ODT, abrir el enlace de compra y
buscar el libro en otras librerías online (Amazon, Casa del Libro, Agapea...).

El programa usa únicamente la biblioteca estándar de Python 3.10 o superior.
No necesita instalación de dependencias externas.

Uso rápido:
    python3 "buscador de libros del sr momo 5000.py"
    python3 "buscador de libros del sr momo 5000.py" --query "ministerio"
    python3 "buscador de libros del sr momo 5000.py" -q "momo" -s 1 -f all

Autor: BENDER35
Licencia: MIT
"""

from __future__ import annotations

import argparse
import concurrent.futures
import datetime as _dt
import html as _html
import json
import os
import re
import sys
import tempfile
import textwrap
import time
import unicodedata
import urllib.error
import urllib.parse
import urllib.request
import webbrowser
import zipfile
from dataclasses import asdict, dataclass, field
from pathlib import Path
from typing import Iterable, Sequence
from xml.sax.saxutils import escape as _xml_escape

APP_NAME = "Buscador de Libros del Sr. Momo 5000"
APP_VERSION = "1.1.0"
BASE_URL = "https://www.mrmomo.es"
CATALOG_URL = BASE_URL + "/catalogo"
USER_AGENT = (
    "BuscadorLibrosSrMomo5000/1.0 "
    "(+https://github.com/BENDER35/buscador-de-libros-del-sr-momo-5000)"
)
CACHE_TTL_SECONDS = 6 * 60 * 60
DEFAULT_LIMIT = 20
BUY_FALLBACK = "https://libros.cc/{slug}.htm?isbn={isbn}"

# ---------------------------------------------------------------------------
# Modelo de datos
# ---------------------------------------------------------------------------


@dataclass
class Book:
    """Ficha de un libro. Los campos de detalle se rellenan bajo demanda."""

    slug: str
    title: str
    authors: list[str] = field(default_factory=list)
    cover: str = ""
    year: int | str = ""
    collection: str = ""
    classification: str = ""
    pages: int | str = ""
    isbn: str = ""
    # Campos que se obtienen de la página de detalle.
    synopsis: str = ""
    review: str = ""
    price: str = ""
    buy_url: str = ""
    detail_url: str = ""
    binding: str = ""
    size: str = ""

    @property
    def authors_text(self) -> str:
        return ", ".join(self.authors) if self.authors else "Autoría no indicada"

    @property
    def buy_link(self) -> str:
        if self.buy_url:
            return self.buy_url
        if self.slug and self.isbn:
            quoted = urllib.parse.quote(self.slug, safe="-._~")
            return BUY_FALLBACK.format(slug=quoted, isbn=urllib.parse.quote(self.isbn))
        return ""

    @property
    def web_link(self) -> str:
        return self.detail_url or (
            BASE_URL + "/libros/" + urllib.parse.quote(self.slug, safe="-._~")
        )


# ---------------------------------------------------------------------------
# Descarga y análisis de la web
# ---------------------------------------------------------------------------


def _http_get(url: str, timeout: int = 35, retries: int = 3) -> str:
    """Descarga una URL con reintentos y cabeceras de navegador."""
    last_error: Exception | None = None
    for attempt in range(1, retries + 1):
        request = urllib.request.Request(
            url,
            headers={
                "User-Agent": USER_AGENT,
                "Accept": "text/html,application/xhtml+xml,application/json;q=0.9,*/*;q=0.8",
                "Accept-Language": "es-ES,es;q=0.9,en;q=0.7",
                "Cache-Control": "no-cache",
            },
        )
        try:
            with urllib.request.urlopen(request, timeout=timeout) as response:
                charset = response.headers.get_content_charset() or "utf-8"
                return response.read().decode(charset, errors="replace")
        except Exception as exc:  # noqa: BLE001 - se reintenta cualquier fallo de red
            last_error = exc
            if attempt < retries:
                time.sleep(0.8 * attempt)
    raise RuntimeError(f"No se pudo descargar {url}: {last_error}") from last_error


def _cache_path() -> Path:
    root = os.environ.get("XDG_CACHE_HOME")
    if root:
        base = Path(root)
    elif os.name == "nt":
        base = Path(os.environ.get("LOCALAPPDATA", Path.home() / "AppData" / "Local"))
    else:
        base = Path.home() / ".cache"
    return base / "buscador-momo5000" / "catalogo.json"


def _rsc_payload(html_text: str) -> str:
    """Extrae y une los fragmentos RSC que Next.js incrusta en la página."""
    calls = re.findall(
        r"self\.__next_f\.push\((\[.*?\])\)</script>", html_text, flags=re.S
    )
    parts: list[str] = []
    for raw in calls:
        try:
            value = json.loads(raw)
        except json.JSONDecodeError:
            continue
        if isinstance(value, list) and len(value) >= 2 and isinstance(value[1], str):
            parts.append(value[1])
    return "".join(parts)


def parse_catalog_html(html_text: str) -> list[Book]:
    """Obtiene los 1.102 libros que la web incluye en el catálogo."""
    rsc = _rsc_payload(html_text)
    marker = '"books":['
    pos = rsc.find(marker)
    if pos < 0:
        raise RuntimeError(
            "La página del catálogo no contiene la lista de libros esperada. "
            "Puede que Mr. Momo haya cambiado su web."
        )
    start = pos + len(marker) - 1  # apunta al '['
    depth = 0
    in_string = False
    escaped = False
    end = -1
    for index in range(start, len(rsc)):
        char = rsc[index]
        if in_string:
            if escaped:
                escaped = False
            elif char == "\\":
                escaped = True
            elif char == '"':
                in_string = False
        else:
            if char == '"':
                in_string = True
            elif char == "[":
                depth += 1
            elif char == "]":
                depth -= 1
                if depth == 0:
                    end = index + 1
                    break
    if end < 0:
        raise RuntimeError("No se pudo delimitar la lista de libros del catálogo.")
    raw_books = json.loads(rsc[start:end])
    books: list[Book] = []
    for item in raw_books:
        if not isinstance(item, dict) or not item.get("slug"):
            continue
        authors = item.get("authors") or []
        if isinstance(authors, str):
            authors = [authors]
        books.append(
            Book(
                slug=str(item.get("slug", "")),
                title=str(item.get("title", "")).strip() or "(Sin título)",
                authors=[str(a).strip() for a in authors if str(a).strip()],
                cover=str(item.get("cover", "") or ""),
                year=item.get("year", ""),
                collection=str(item.get("collection", "") or ""),
                classification=str(item.get("classification", "") or ""),
                pages=item.get("pages", ""),
                isbn=str(item.get("isbn", "") or ""),
            )
        )
    if not books:
        raise RuntimeError("El catálogo se descargó, pero no se encontró ningún libro.")
    return books


def _clean_html(fragment: str) -> str:
    """Convierte un fragmento HTML en texto plano legible."""
    if not fragment:
        return ""
    fragment = re.sub(r"<!--.*?-->", "", fragment, flags=re.S)
    fragment = re.sub(r"(?i)<br\s*/?>", "\n", fragment)
    fragment = re.sub(r"(?i)</p\s*>", "\n\n", fragment)
    fragment = re.sub(r"(?i)</div\s*>", "\n", fragment)
    fragment = re.sub(r"<[^>]+>", "", fragment, flags=re.S)
    fragment = _html.unescape(fragment)
    fragment = fragment.replace("\xa0", " ")
    lines = [re.sub(r"[ \t]+", " ", line).strip() for line in fragment.splitlines()]
    text = "\n".join(lines)
    text = re.sub(r"\n{3,}", "\n\n", text)
    return text.strip()


def _first(pattern: str, text: str, default: str = "") -> str:
    match = re.search(pattern, text, flags=re.S | re.I)
    return match.group(1) if match else default


def parse_detail_html(html_text: str, book: Book) -> Book:
    """Completa una ficha con los datos de su página de detalle."""
    enriched = Book(**asdict(book))
    enriched.detail_url = book.web_link
    enriched.title = _clean_html(
        _first(r'<h1[^>]*class="[^"]*detail-title[^"]*"[^>]*>(.*?)</h1>', html_text)
    ) or enriched.title

    author_text = _clean_html(
        _first(r'<a[^>]*class="detail-author"[^>]*>(.*?)</a>', html_text)
    )
    author_text = re.sub(r"(?i)^\s*por\s+", "", author_text).strip()
    if author_text:
        enriched.authors = [author_text]

    enriched.review = _clean_html(
        _first(r'<p[^>]*class="[^"]*detail-review[^"]*"[^>]*>(.*?)</p>', html_text)
    )
    enriched.synopsis = _clean_html(
        _first(
            r'<div[^>]*class="[^"]*detail-synopsis[^"]*"[^>]*>(.*?)</div>',
            html_text,
        )
    )

    cover = _first(
        r'<div[^>]*class="[^"]*detail-cover[^"]*"[^>]*>.*?<img[^>]*src="([^"]+)"',
        html_text,
    )
    if cover:
        enriched.cover = _html.unescape(cover)

    buy_match = re.search(
        r'<a[^>]*class="[^"]*detail-buy[^"]*"[^>]*href="([^"]+)"[^>]*>(.*?)</a>',
        html_text,
        flags=re.S | re.I,
    )
    if buy_match:
        enriched.buy_url = _html.unescape(buy_match.group(1)).strip()
        buy_text = _clean_html(buy_match.group(2))
        price_match = re.search(r"([0-9][0-9.,]*\s*€)", buy_text)
        if price_match:
            enriched.price = price_match.group(1).strip()

    specs_block = _first(
        r'<div[^>]*class="[^"]*detail-specs[^"]*"[^>]*>(.*?)</div>\s*</section>',
        html_text,
    )
    if not specs_block:
        specs_block = _first(
            r'<div[^>]*class="[^"]*detail-specs[^"]*"[^>]*>(.*?)</section>',
            html_text,
        )
    specs: dict[str, str] = {}
    for key, value in re.findall(
        r"<dt[^>]*>(.*?)</dt>\s*<dd[^>]*>(.*?)</dd>", specs_block, flags=re.S | re.I
    ):
        specs[_clean_html(key).casefold()] = _clean_html(value)
    for key, value in specs.items():
        if key == "colección":
            enriched.collection = value
        elif key == "clasificación":
            enriched.classification = value
        elif key == "año":
            enriched.year = value
        elif key == "páginas":
            enriched.pages = value
        elif key == "encuadernación":
            enriched.binding = value
        elif key == "tamaño":
            enriched.size = value
        elif key == "isbn":
            enriched.isbn = value
    if not enriched.price:
        enriched.price = "Consultar en la web"
    return enriched


def load_catalog(force_refresh: bool = False, cache_file: Path | None = None) -> list[Book]:
    """Carga el catálogo, usando una caché local de 6 horas cuando es posible."""
    cache = cache_file or _cache_path()
    if not force_refresh and cache.exists():
        try:
            payload = json.loads(cache.read_text(encoding="utf-8"))
            fetched = float(payload.get("fetched_at", 0))
            if time.time() - fetched < CACHE_TTL_SECONDS:
                books = [Book(**item) for item in payload.get("books", [])]
                if books:
                    return books
        except (OSError, ValueError, TypeError):
            pass

    try:
        html_text = _http_get(CATALOG_URL)
        books = parse_catalog_html(html_text)
    except Exception:
        if cache.exists():
            try:
                payload = json.loads(cache.read_text(encoding="utf-8"))
                books = [Book(**item) for item in payload.get("books", [])]
                if books:
                    print(
                        "Aviso: no se pudo actualizar el catálogo; se usa la copia local.",
                        file=sys.stderr,
                    )
                    return books
            except (OSError, ValueError, TypeError):
                pass
        raise

    try:
        cache.parent.mkdir(parents=True, exist_ok=True)
        cache.write_text(
            json.dumps(
                {"fetched_at": time.time(), "books": [asdict(b) for b in books]},
                ensure_ascii=False,
            ),
            encoding="utf-8",
        )
    except OSError:
        pass
    return books


def fetch_detail(book: Book) -> Book:
    """Descarga y analiza la ficha individual del libro."""
    return parse_detail_html(_http_get(book.web_link), book)


# ---------------------------------------------------------------------------
# Búsqueda
# ---------------------------------------------------------------------------


def normalize(text: object) -> str:
    """Minúsculas, sin acentos y con espacios normalizados."""
    value = unicodedata.normalize("NFKD", str(text or ""))
    value = "".join(char for char in value if not unicodedata.combining(char))
    value = value.casefold()
    return re.sub(r"\s+", " ", value).strip()


def search_books(books: Sequence[Book], query: str, limit: int = DEFAULT_LIMIT) -> list[Book]:
    """Busca por título, autoría, colección, clasificación, ISBN o año."""
    query_norm = normalize(query)
    if not query_norm:
        return list(books[:limit])
    tokens = query_norm.split()

    scored: list[tuple[int, str, Book]] = []
    for book in books:
        fields = [
            normalize(book.title),
            normalize(book.authors_text),
            normalize(book.collection),
            normalize(book.classification),
            normalize(book.isbn),
            normalize(book.year),
            normalize(book.slug.replace("-", " ")),
        ]
        haystack = " | ".join(fields)
        if not all(token in haystack for token in tokens):
            continue
        score = 0
        title = fields[0]
        authors = fields[1]
        if title == query_norm:
            score += 200
        if title.startswith(query_norm):
            score += 100
        if query_norm in title:
            score += 60
        if query_norm in authors:
            score += 35
        for token in tokens:
            if token in title:
                score += 12
            if token in authors:
                score += 6
        scored.append((score, title, book))

    scored.sort(key=lambda item: (-item[0], item[1], item[2].year))
    return [item[2] for item in scored[: max(1, limit)]]


# ---------------------------------------------------------------------------
# Documentos: datos comunes
# ---------------------------------------------------------------------------


def _generated_at() -> str:
    return _dt.datetime.now().astimezone().strftime("%d/%m/%Y %H:%M")


def document_sections(book: Book) -> list[tuple[str, str]]:
    """Secciones (tipo, texto) que comparten los tres formatos."""
    rows: list[tuple[str, str]] = [
        ("title", APP_NAME),
        ("subtitle", "Ficha informativa del libro"),
        ("meta", f"Generado el {_generated_at()} desde {BASE_URL}"),
        ("h1", book.title),
        ("author", f"por {book.authors_text}"),
    ]
    if book.review:
        rows.append(("quote", book.review))
    rows.append(("h2", "Datos del libro"))
    data = [
        ("Colección", book.collection),
        ("Clasificación", book.classification),
        ("Año", book.year),
        ("Páginas", book.pages),
        ("Encuadernación", book.binding),
        ("Tamaño", book.size),
        ("ISBN", book.isbn),
        ("Precio", book.price),
    ]
    for label, value in data:
        if str(value or "").strip():
            rows.append(("kv", f"{label}: {value}"))
    rows.append(("h2", "Sinopsis"))
    rows.append(("body", book.synopsis or "No disponible en la ficha de la web."))
    rows.append(("h2", "Comprar el libro"))
    if book.buy_link:
        rows.append(("body", "Enlace de compra directa:"))
        rows.append(("link", book.buy_link))
    else:
        rows.append(("body", "La web no ha facilitado un enlace de compra para este título."))
    rows.append(("body", f"Página del libro en Mr. Momo: {book.web_link}"))
    rows.append(("h2", "Fuente y aviso"))
    rows.append(
        (
            "small",
            "Información obtenida del catálogo público de www.mrmomo.es. "
            "Este documento es una ficha informativa y no reproduce el contenido "
            "del libro. Los precios y la disponibilidad pueden cambiar; confirma "
            "los datos en la página de compra.",
        )
    )
    rows.append(("small", f"Generado por {APP_NAME} v{APP_VERSION} · Licencia MIT."))
    return rows


def safe_filename(title: str, max_length: int = 80) -> str:
    value = unicodedata.normalize("NFKD", title)
    value = "".join(char for char in value if not unicodedata.combining(char))
    value = re.sub(r"[^A-Za-z0-9._ -]+", "", value)
    value = re.sub(r"\s+", "_", value).strip("._- ")
    return (value or "libro")[:max_length]


# ---------------------------------------------------------------------------
# PDF (generador mínimo, sin dependencias)
# ---------------------------------------------------------------------------


def _pdf_escape(text: str) -> bytes:
    raw = text.encode("cp1252", errors="replace")
    return raw.replace(b"\\", b"\\\\").replace(b"(", b"\\(").replace(b")", b"\\)")


def _wrap(text: str, width_chars: int) -> list[str]:
    text = str(text or "").replace("\t", "    ")
    result: list[str] = []
    for paragraph in text.splitlines() or [""]:
        if not paragraph.strip():
            result.append("")
            continue
        result.extend(
            textwrap.wrap(
                paragraph,
                width=max(12, width_chars),
                break_long_words=True,
                break_on_hyphens=False,
                replace_whitespace=True,
            )
            or [""]
        )
    return result


def _pdf_pages(rows: Sequence[tuple[str, str]]) -> list[list[tuple[int, float, str, int, str]]]:
    pages: list[list[tuple[int, float, str, int, str]]] = []
    current: list[tuple[int, float, str, int, str]] = []
    y = 790.0
    left = 52

    def new_page() -> None:
        nonlocal current, y
        if current:
            pages.append(current)
        current = []
        y = 790.0

    for kind, text in rows:
        if kind in ("title", "subtitle", "meta", "h1", "author", "quote", "h2"):
            size = {
                "title": 20,
                "subtitle": 12,
                "meta": 9,
                "h1": 17,
                "author": 11,
                "quote": 11,
                "h2": 13,
            }[kind]
        else:
            size = 10 if kind == "small" else 11
        font = "F2" if kind in ("title", "h1", "h2", "author") else "F1"
        indent = 0
        width = 495
        if kind == "quote":
            indent = 16
            width = 470
        elif kind == "kv":
            indent = 8
            width = 480
        gap_after = {"title": 6, "subtitle": 2, "meta": 14, "h1": 4, "author": 10,
                     "quote": 12, "h2": 6, "kv": 2, "body": 8, "small": 3,
                     "link": 3}.get(kind, 4)
        for line in _wrap(text, int(width / (size * 0.49))):
            if y < 62:
                new_page()
            current.append((left + indent, y, font, size, line))
            y -= size * 1.38
        y -= gap_after
    if current:
        pages.append(current)
    return pages


def write_pdf(book: Book, path: Path) -> Path:
    pages = _pdf_pages(document_sections(book))
    page_count = len(pages)
    font_regular = 3 + 2 * page_count
    font_bold = font_regular + 1
    objects: dict[int, bytes] = {}
    objects[1] = b"<< /Type /Catalog /Pages 2 0 R >>"
    kids = " ".join(f"{3 + 2 * index} 0 R" for index in range(page_count))
    objects[2] = f"<< /Type /Pages /Kids [{kids}] /Count {page_count} >>".encode()
    for index, lines in enumerate(pages):
        page_id = 3 + 2 * index
        content_id = page_id + 1
        objects[page_id] = (
            f"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] "
            f"/Resources << /Font << /F1 {font_regular} 0 R /F2 {font_bold} 0 R >> >> "
            f"/Contents {content_id} 0 R >>"
        ).encode()
        stream = bytearray()
        for x, y, font, size, line in lines:
            stream += b"BT /" + font.encode() + b" " + str(size).encode()
            stream += b" Tf 1 0 0 1 " + str(round(x, 2)).encode() + b" "
            stream += str(round(y, 2)).encode() + b" Tm ("
            stream += _pdf_escape(line) + b") Tj ET\n"
        objects[content_id] = (
            f"<< /Length {len(stream)} >>\nstream\n".encode()
            + bytes(stream)
            + b"\nendstream"
        )
    objects[font_regular] = (
        b"<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica "
        b"/Encoding /WinAnsiEncoding >>"
    )
    objects[font_bold] = (
        b"<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold "
        b"/Encoding /WinAnsiEncoding >>"
    )
    objects[1] = (
        b"<< /Type /Catalog /Pages 2 0 R /Lang (es-ES) "
        b"/ViewerPreferences << /DisplayDocTitle true >> >>"
    )
    max_id = max(objects)
    buffer = bytearray(b"%PDF-1.4\n%\xe2\xe3\xcf\xd3\n")
    offsets = [0] * (max_id + 1)
    for object_id in range(1, max_id + 1):
        offsets[object_id] = len(buffer)
        buffer += f"{object_id} 0 obj\n".encode() + objects[object_id] + b"\nendobj\n"
    xref_pos = len(buffer)
    buffer += f"xref\n0 {max_id + 1}\n".encode()
    buffer += b"0000000000 65535 f \n"
    for object_id in range(1, max_id + 1):
        buffer += f"{offsets[object_id]:010d} 00000 n \n".encode()
    buffer += (
        f"trailer\n<< /Size {max_id + 1} /Root 1 0 R >>\nstartxref\n{xref_pos}\n%%EOF\n"
    ).encode()
    path.write_bytes(bytes(buffer))
    return path


# ---------------------------------------------------------------------------
# DOCX (OOXML mínimo, sin dependencias)
# ---------------------------------------------------------------------------


def _xml(text: object) -> str:
    return _xml_escape(str(text or ""), {'"': "&quot;"})


def _docx_runs(text: str, *, bold: bool = False, color: str | None = None,
               size: int | None = None) -> str:
    properties = []
    if bold:
        properties.append("<w:b/>")
    if color:
        properties.append(f'<w:color w:val="{color}"/>')
    if size:
        properties.append(f'<w:sz w:val="{size}"/><w:szCs w:val="{size}"/>')
    rpr = f"<w:rPr>{''.join(properties)}</w:rPr>" if properties else ""
    lines = str(text or "").split("\n")
    runs = []
    for index, line in enumerate(lines):
        if index:
            runs.append("<w:br/>")
        runs.append(
            f'<w:r>{rpr}<w:t xml:space="preserve">{_xml(line)}</w:t></w:r>'
        )
    return "".join(runs)


def write_docx(book: Book, path: Path) -> Path:
    rows = document_sections(book)
    buy_link = book.buy_link
    paragraphs: list[str] = []
    for kind, text in rows:
        if kind == "title":
            paragraphs.append(
                '<w:p><w:pPr><w:pStyle w:val="Title"/></w:pPr>'
                + _docx_runs(text, bold=True, size=40, color="1F4E79")
                + "</w:p>"
            )
        elif kind == "subtitle":
            paragraphs.append(
                '<w:p><w:pPr><w:pStyle w:val="Subtitle"/></w:pPr>'
                + _docx_runs(text, size=26, color="555555")
                + "</w:p>"
            )
        elif kind == "meta":
            paragraphs.append(
                '<w:p><w:pPr><w:spacing w:after="240"/></w:pPr>'
                + _docx_runs(text, size=18, color="666666")
                + "</w:p>"
            )
        elif kind == "h1":
            paragraphs.append(
                '<w:p><w:pPr><w:pStyle w:val="Heading1"/></w:pPr>'
                + _docx_runs(text, bold=True, size=32, color="1F4E79")
                + "</w:p>"
            )
        elif kind == "h2":
            paragraphs.append(
                '<w:p><w:pPr><w:pStyle w:val="Heading2"/></w:pPr>'
                + _docx_runs(text, bold=True, size=26, color="2E75B6")
                + "</w:p>"
            )
        elif kind == "author":
            paragraphs.append(
                '<w:p><w:pPr><w:spacing w:after="120"/></w:pPr>'
                + _docx_runs(text, bold=True, size=22, color="333333")
                + "</w:p>"
            )
        elif kind == "quote":
            paragraphs.append(
                '<w:p><w:pPr><w:ind w:left="567" w:right="567"/>'
                '<w:spacing w:before="120" w:after="200"/></w:pPr>'
                + _docx_runs(text, size=22, color="555555")
                + "</w:p>"
            )
        elif kind == "kv":
            label, _, value = text.partition(": ")
            paragraphs.append(
                '<w:p><w:pPr><w:spacing w:after="60"/></w:pPr>'
                + _docx_runs(label + ": ", bold=True, size=21)
                + _docx_runs(value, size=21)
                + "</w:p>"
            )
        elif kind == "link" and buy_link:
            paragraphs.append(
                '<w:p><w:pPr><w:spacing w:after="120"/></w:pPr>'
                '<w:hyperlink r:id="rIdBuy">'
                + _docx_runs(text, bold=True, size=22, color="0563C1")
                + "</w:hyperlink></w:p>"
            )
        elif kind == "small":
            paragraphs.append(
                '<w:p><w:pPr><w:spacing w:after="80"/></w:pPr>'
                + _docx_runs(text, size=17, color="666666")
                + "</w:p>"
            )
        else:
            paragraphs.append(
                '<w:p><w:pPr><w:spacing w:after="160"/></w:pPr>'
                + _docx_runs(text, size=21)
                + "</w:p>"
            )

    document_xml = (
        '<?xml version="1.0" encoding="UTF-8" standalone="yes"?>'
        '<w:document xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main" '
        'xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships">'
        "<w:body>"
        + "".join(paragraphs)
        + '<w:sectPr><w:pgSz w:w="11906" w:h="16838"/>'
        '<w:pgMar w:top="1134" w:right="1134" w:bottom="1134" w:left="1134" '
        'w:header="708" w:footer="708" w:gutter="0"/></w:sectPr>'
        "</w:body></w:document>"
    )
    styles_xml = (
        '<?xml version="1.0" encoding="UTF-8" standalone="yes"?>'
        '<w:styles xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main">'
        "<w:docDefaults><w:rPrDefault><w:rPr>"
        '<w:rFonts w:ascii="Calibri" w:hAnsi="Calibri" w:eastAsia="Calibri" w:cs="Calibri"/>'
        '<w:sz w:val="21"/><w:szCs w:val="21"/><w:lang w:val="es-ES"/>'
        "</w:rPr></w:rPrDefault><w:pPrDefault><w:pPr>"
        '<w:spacing w:after="120" w:line="276" w:lineRule="auto"/>'
        "</w:pPr></w:pPrDefault></w:docDefaults>"
        '<w:style w:type="paragraph" w:default="1" w:styleId="Normal">'
        '<w:name w:val="Normal"/><w:qFormat/></w:style>'
        '<w:style w:type="paragraph" w:styleId="Title"><w:name w:val="Title"/>'
        '<w:basedOn w:val="Normal"/><w:next w:val="Normal"/><w:qFormat/>'
        '<w:pPr><w:spacing w:after="120"/></w:pPr></w:style>'
        '<w:style w:type="paragraph" w:styleId="Subtitle"><w:name w:val="Subtitle"/>'
        '<w:basedOn w:val="Normal"/><w:next w:val="Normal"/><w:qFormat/></w:style>'
        '<w:style w:type="paragraph" w:styleId="Heading1"><w:name w:val="heading 1"/>'
        '<w:basedOn w:val="Normal"/><w:next w:val="Normal"/><w:qFormat/>'
        '<w:pPr><w:keepNext/><w:spacing w:before="360" w:after="160"/>'
        '<w:outlineLvl w:val="0"/></w:pPr></w:style>'
        '<w:style w:type="paragraph" w:styleId="Heading2"><w:name w:val="heading 2"/>'
        '<w:basedOn w:val="Normal"/><w:next w:val="Normal"/><w:qFormat/>'
        '<w:pPr><w:keepNext/><w:spacing w:before="240" w:after="120"/>'
        '<w:outlineLvl w:val="1"/></w:pPr></w:style>'
        "</w:styles>"
    )
    rels_xml = (
        '<?xml version="1.0" encoding="UTF-8" standalone="yes"?>'
        '<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">'
        '<Relationship Id="rIdStyles" '
        'Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles" '
        'Target="styles.xml"/>'
    )
    if buy_link:
        rels_xml += (
            '<Relationship Id="rIdBuy" '
            'Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/hyperlink" '
            f'Target="{_xml(buy_link)}" TargetMode="External"/>'
        )
    rels_xml += "</Relationships>"
    root_rels = (
        '<?xml version="1.0" encoding="UTF-8" standalone="yes"?>'
        '<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">'
        '<Relationship Id="rId1" '
        'Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" '
        'Target="word/document.xml"/>'
        '<Relationship Id="rId2" '
        'Type="http://schemas.openxmlformats.org/package/2006/relationships/metadata/core-properties" '
        'Target="docProps/core.xml"/>'
        '<Relationship Id="rId3" '
        'Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/extended-properties" '
        'Target="docProps/app.xml"/>'
        "</Relationships>"
    )
    content_types = (
        '<?xml version="1.0" encoding="UTF-8" standalone="yes"?>'
        '<Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types">'
        '<Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/>'
        '<Default Extension="xml" ContentType="application/xml"/>'
        '<Override PartName="/word/document.xml" '
        'ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml"/>'
        '<Override PartName="/word/styles.xml" '
        'ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.styles+xml"/>'
        '<Override PartName="/docProps/core.xml" '
        'ContentType="application/vnd.openxmlformats-package.core-properties+xml"/>'
        '<Override PartName="/docProps/app.xml" '
        'ContentType="application/vnd.openxmlformats-officedocument.extended-properties+xml"/>'
        "</Types>"
    )
    now = _dt.datetime.now(_dt.timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ")
    core_xml = (
        '<?xml version="1.0" encoding="UTF-8" standalone="yes"?>'
        '<cp:coreProperties '
        'xmlns:cp="http://schemas.openxmlformats.org/package/2006/metadata/core-properties" '
        'xmlns:dc="http://purl.org/dc/elements/1.1/" '
        'xmlns:dcterms="http://purl.org/dc/terms/" '
        'xmlns:dcmitype="http://purl.org/dc/dcmitype/" '
        'xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance">'
        f"<dc:title>{_xml(book.title)}</dc:title>"
        f"<dc:creator>{_xml(book.authors_text)}</dc:creator>"
        f"<cp:lastModifiedBy>{_xml(APP_NAME)}</cp:lastModifiedBy>"
        f'<dcterms:created xsi:type="dcterms:W3CDTF">{now}</dcterms:created>'
        f'<dcterms:modified xsi:type="dcterms:W3CDTF">{now}</dcterms:modified>'
        "</cp:coreProperties>"
    )
    app_xml = (
        '<?xml version="1.0" encoding="UTF-8" standalone="yes"?>'
        '<Properties xmlns="http://schemas.openxmlformats.org/officeDocument/2006/extended-properties" '
        'xmlns:vt="http://schemas.openxmlformats.org/officeDocument/2006/docPropsVTypes">'
        f"<Application>{_xml(APP_NAME)}</Application>"
        "<DocSecurity>0</DocSecurity><ScaleCrop>false</ScaleCrop>"
        f"<Company>{_xml(APP_NAME)}</Company>"
        "<LinksUpToDate>false</LinksUpToDate><SharedDoc>false</SharedDoc>"
        "<HyperlinksChanged>false</HyperlinksChanged><AppVersion>1.0</AppVersion>"
        "</Properties>"
    )
    with zipfile.ZipFile(path, "w", compression=zipfile.ZIP_DEFLATED) as archive:
        archive.writestr("[Content_Types].xml", content_types)
        archive.writestr("_rels/.rels", root_rels)
        archive.writestr("word/document.xml", document_xml)
        archive.writestr("word/styles.xml", styles_xml)
        archive.writestr("word/_rels/document.xml.rels", rels_xml)
        archive.writestr("docProps/core.xml", core_xml)
        archive.writestr("docProps/app.xml", app_xml)
    return path


# ---------------------------------------------------------------------------
# ODT (OpenDocument Text mínimo, sin dependencias)
# ---------------------------------------------------------------------------


def _odt_text(text: str) -> str:
    escaped = _xml(text)
    return escaped.replace("\n", "<text:line-break/>")


def write_odt(book: Book, path: Path) -> Path:
    rows = document_sections(book)
    buy_link = book.buy_link
    body: list[str] = []
    for kind, text in rows:
        if kind == "title":
            body.append(
                '<text:h text:style-name="Title" text:outline-level="1">'
                f"{_odt_text(text)}</text:h>"
            )
        elif kind == "subtitle":
            body.append(f'<text:p text:style-name="Subtitle">{_odt_text(text)}</text:p>')
        elif kind == "meta":
            body.append(f'<text:p text:style-name="Meta">{_odt_text(text)}</text:p>')
        elif kind == "h1":
            body.append(
                '<text:h text:style-name="Heading_20_1" text:outline-level="1">'
                f"{_odt_text(text)}</text:h>"
            )
        elif kind == "h2":
            body.append(
                '<text:h text:style-name="Heading_20_2" text:outline-level="2">'
                f"{_odt_text(text)}</text:h>"
            )
        elif kind == "author":
            body.append(f'<text:p text:style-name="Author">{_odt_text(text)}</text:p>')
        elif kind == "quote":
            body.append(f'<text:p text:style-name="Quote">{_odt_text(text)}</text:p>')
        elif kind == "kv":
            label, _, value = text.partition(": ")
            body.append(
                '<text:p text:style-name="Data">'
                f'<text:span text:style-name="Bold">{_odt_text(label + ": ")}</text:span>'
                f"{_odt_text(value)}</text:p>"
            )
        elif kind == "link" and buy_link:
            body.append(
                '<text:p text:style-name="Link"><text:a xlink:type="simple" '
                f'xlink:href="{_xml(buy_link)}">{_odt_text(text)}</text:a></text:p>'
            )
        elif kind == "small":
            body.append(f'<text:p text:style-name="Small">{_odt_text(text)}</text:p>')
        else:
            body.append(f'<text:p text:style-name="Body">{_odt_text(text)}</text:p>')

    content_xml = (
        '<?xml version="1.0" encoding="UTF-8"?>'
        '<office:document-content '
        'xmlns:office="urn:oasis:names:tc:opendocument:xmlns:office:1.0" '
        'xmlns:text="urn:oasis:names:tc:opendocument:xmlns:text:1.0" '
        'xmlns:style="urn:oasis:names:tc:opendocument:xmlns:style:1.0" '
        'xmlns:fo="urn:oasis:names:tc:opendocument:xmlns:xsl-fo-compatible:1.0" '
        'xmlns:xlink="http://www.w3.org/1999/xlink" '
        'office:version="1.2">'
        "<office:automatic-styles>"
        '<style:style style:name="Title" style:family="paragraph">'
        '<style:paragraph-properties fo:margin-bottom="0.2in"/>'
        '<style:text-properties fo:font-size="20pt" fo:font-weight="bold" fo:color="#1F4E79"/>'
        "</style:style>"
        '<style:style style:name="Subtitle" style:family="paragraph">'
        '<style:text-properties fo:font-size="12pt" fo:color="#555555"/>'
        "</style:style>"
        '<style:style style:name="Meta" style:family="paragraph">'
        '<style:paragraph-properties fo:margin-bottom="0.3in"/>'
        '<style:text-properties fo:font-size="9pt" fo:color="#666666"/>'
        "</style:style>"
        '<style:style style:name="Heading_20_1" style:family="paragraph" '
        'style:parent-style-name="Heading">'
        '<style:paragraph-properties fo:margin-top="0.35in" fo:margin-bottom="0.15in"/>'
        '<style:text-properties fo:font-size="17pt" fo:font-weight="bold" fo:color="#1F4E79"/>'
        "</style:style>"
        '<style:style style:name="Heading_20_2" style:family="paragraph" '
        'style:parent-style-name="Heading">'
        '<style:paragraph-properties fo:margin-top="0.25in" fo:margin-bottom="0.1in"/>'
        '<style:text-properties fo:font-size="13pt" fo:font-weight="bold" fo:color="#2E75B6"/>'
        "</style:style>"
        '<style:style style:name="Author" style:family="paragraph">'
        '<style:text-properties fo:font-size="11pt" fo:font-weight="bold"/>'
        "</style:style>"
        '<style:style style:name="Quote" style:family="paragraph">'
        '<style:paragraph-properties fo:margin-left="0.4in" fo:margin-right="0.4in"/>'
        '<style:text-properties fo:font-size="11pt" fo:font-style="italic" fo:color="#555555"/>'
        "</style:style>"
        '<style:style style:name="Data" style:family="paragraph">'
        '<style:paragraph-properties fo:margin-bottom="0.03in"/>'
        '<style:text-properties fo:font-size="11pt"/>'
        "</style:style>"
        '<style:style style:name="Body" style:family="paragraph">'
        '<style:paragraph-properties fo:margin-bottom="0.1in"/>'
        '<style:text-properties fo:font-size="11pt"/>'
        "</style:style>"
        '<style:style style:name="Small" style:family="paragraph">'
        '<style:paragraph-properties fo:margin-bottom="0.05in"/>'
        '<style:text-properties fo:font-size="8.5pt" fo:color="#666666"/>'
        "</style:style>"
        '<style:style style:name="Link" style:family="paragraph">'
        '<style:text-properties fo:font-size="10pt" fo:color="#0563C1" '
        'style:text-underline-style="solid"/>'
        "</style:style>"
        '<style:style style:name="Bold" style:family="text">'
        '<style:text-properties fo:font-weight="bold"/>'
        "</style:style>"
        "</office:automatic-styles>"
        "<office:body><office:text>"
        + "".join(body)
        + "</office:text></office:body></office:document-content>"
    )
    styles_xml = (
        '<?xml version="1.0" encoding="UTF-8"?>'
        '<office:document-styles '
        'xmlns:office="urn:oasis:names:tc:opendocument:xmlns:office:1.0" '
        'xmlns:style="urn:oasis:names:tc:opendocument:xmlns:style:1.0" '
        'xmlns:fo="urn:oasis:names:tc:opendocument:xmlns:xsl-fo-compatible:1.0" '
        'office:version="1.2">'
        "<office:styles>"
        '<style:style style:name="Standard" style:family="paragraph">'
        '<style:paragraph-properties fo:margin-bottom="0.1in"/>'
        '<style:text-properties fo:font-size="11pt" fo:font-family="Liberation Serif"/>'
        "</style:style>"
        '<style:style style:name="Heading" style:family="paragraph" '
        'style:parent-style-name="Standard">'
        '<style:paragraph-properties fo:keep-with-next="always"/>'
        '<style:text-properties fo:font-weight="bold"/>'
        "</style:style>"
        "</office:styles>"
        "<office:automatic-styles/>"
        "<office:master-styles>"
        '<style:master-page style:name="Standard" style:page-layout-name="Mpm1"/>'
        "</office:master-styles>"
        "</office:document-styles>"
    )
    meta_xml = (
        '<?xml version="1.0" encoding="UTF-8"?>'
        '<office:document-meta '
        'xmlns:office="urn:oasis:names:tc:opendocument:xmlns:office:1.0" '
        'xmlns:meta="urn:oasis:names:tc:opendocument:xmlns:meta:1.0" '
        'xmlns:dc="http://purl.org/dc/elements/1.1/" '
        'office:version="1.2"><office:meta>'
        f"<dc:title>{_xml(book.title)}</dc:title>"
        f"<dc:creator>{_xml(book.authors_text)}</dc:creator>"
        f"<meta:generator>{_xml(APP_NAME)} {APP_VERSION}</meta:generator>"
        f"<dc:description>Ficha informativa generada desde {BASE_URL}</dc:description>"
        "</office:meta></office:document-meta>"
    )
    settings_xml = (
        '<?xml version="1.0" encoding="UTF-8"?>'
        '<office:document-settings '
        'xmlns:office="urn:oasis:names:tc:opendocument:xmlns:office:1.0" '
        'xmlns:config="urn:oasis:names:tc:opendocument:xmlns:config:1.0" '
        'office:version="1.2"><office:settings>'
        '<config:config-item-set config:name="ooo:view-settings">'
        '<config:config-item config:name="ViewAreaTop" config:type="long">0</config:config-item>'
        '<config:config-item config:name="ViewAreaLeft" config:type="long">0</config:config-item>'
        '<config:config-item config:name="ViewAreaWidth" config:type="long">20000</config:config-item>'
        '<config:config-item config:name="ViewAreaHeight" config:type="long">20000</config:config-item>'
        "</config:config-item-set></office:settings></office:document-settings>"
    )
    manifest_xml = (
        '<?xml version="1.0" encoding="UTF-8"?>'
        '<manifest:manifest '
        'xmlns:manifest="urn:oasis:names:tc:opendocument:xmlns:manifest:1.0" '
        'manifest:version="1.2">'
        '<manifest:file-entry manifest:full-path="/" '
        'manifest:version="1.2" manifest:media-type="application/vnd.oasis.opendocument.text"/>'
        '<manifest:file-entry manifest:full-path="content.xml" manifest:media-type="text/xml"/>'
        '<manifest:file-entry manifest:full-path="styles.xml" manifest:media-type="text/xml"/>'
        '<manifest:file-entry manifest:full-path="meta.xml" manifest:media-type="text/xml"/>'
        '<manifest:file-entry manifest:full-path="settings.xml" manifest:media-type="text/xml"/>'
        "</manifest:manifest>"
    )
    with zipfile.ZipFile(path, "w") as archive:
        info = zipfile.ZipInfo("mimetype", date_time=(2026, 1, 1, 0, 0, 0))
        info.compress_type = zipfile.ZIP_STORED
        archive.writestr(info, "application/vnd.oasis.opendocument.text")
        for name, data in (
            ("content.xml", content_xml),
            ("styles.xml", styles_xml),
            ("meta.xml", meta_xml),
            ("settings.xml", settings_xml),
            ("META-INF/manifest.xml", manifest_xml),
        ):
            archive.writestr(name, data, compress_type=zipfile.ZIP_DEFLATED)
    return path


# ---------------------------------------------------------------------------
# Guardado y presentación
# ---------------------------------------------------------------------------


def save_book(book: Book, fmt: str, output_dir: Path) -> list[Path]:
    fmt = fmt.casefold()
    formats = ["pdf", "docx", "odt"] if fmt == "all" else [fmt]
    valid = {"pdf", "docx", "odt", "all"}
    if fmt not in valid:
        raise ValueError(f"Formato no válido: {fmt}. Usa pdf, docx, odt o all.")
    output_dir.mkdir(parents=True, exist_ok=True)
    base = safe_filename(book.title)
    paths: list[Path] = []
    for extension in formats:
        path = output_dir / f"{base}.{extension}"
        if extension == "pdf":
            write_pdf(book, path)
        elif extension == "docx":
            write_docx(book, path)
        else:
            write_odt(book, path)
        paths.append(path)
    return paths


def print_book(book: Book, number: int | None = None) -> None:
    prefix = f"[{number}] " if number is not None else ""
    year = f" ({book.year})" if book.year else ""
    print(f"{prefix}{book.title}{year}")
    print(f"    {book.authors_text}")
    extra = []
    if book.collection:
        extra.append(book.collection)
    if book.isbn:
        extra.append("ISBN " + book.isbn)
    if book.price:
        extra.append(book.price)
    if extra:
        print("    " + " · ".join(extra))


def print_detail(book: Book) -> None:
    print()
    print("=" * 72)
    print(book.title)
    print("=" * 72)
    print(f"Autoría: {book.authors_text}")
    for label, value in (
        ("Colección", book.collection),
        ("Clasificación", book.classification),
        ("Año", book.year),
        ("Páginas", book.pages),
        ("Encuadernación", book.binding),
        ("Tamaño", book.size),
        ("ISBN", book.isbn),
        ("Precio", book.price),
    ):
        if str(value or "").strip():
            print(f"{label}: {value}")
    if book.review:
        print(f"\n{book.review}")
    if book.synopsis:
        print("\nSinopsis:")
        print(textwrap.fill(book.synopsis, width=88))
    print(f"\nWeb: {book.web_link}")
    if book.buy_link:
        print(f"Comprar: {book.buy_link}")


def open_buy(book: Book) -> bool:
    url = book.buy_link
    if not url:
        print("Este libro no tiene enlace de compra disponible.", file=sys.stderr)
        return False
    print(f"Abriendo enlace de compra: {url}")
    try:
        return bool(webbrowser.open(url))
    except Exception as exc:  # noqa: BLE001
        print(f"No se pudo abrir el navegador: {exc}", file=sys.stderr)
        return False


# ---------------------------------------------------------------------------
# Librerías online
# ---------------------------------------------------------------------------


@dataclass(frozen=True)
class Store:
    """Buscador público de una librería online."""

    key: str
    name: str
    template: str
    manual: bool = False


STORES: tuple[Store, ...] = (
    Store("libroscc", "Libros.cc (editorial)", "{buy}"),
    Store(
        "todostuslibros",
        "Todos tus libros (CEGAL)",
        "https://www.todostuslibros.com/busquedas?keyword={query}",
    ),
    Store(
        "agapea",
        "Agapea",
        "https://www.agapea.com/buscar/buscador.php?texto={query}",
    ),
    Store(
        "casadellibro",
        "Casa del Libro",
        "https://www.casadellibro.com/?query={query}",
        manual=True,
    ),
    Store(
        "iberlibro",
        "Iberlibro",
        "https://www.iberlibro.com/servlet/SearchResults?kn={query}&sts=t",
    ),
    Store(
        "amazon",
        "Amazon.es",
        "https://www.amazon.es/s?k={query}",
        manual=True,
    ),
    Store(
        "fnac",
        "FNAC",
        "https://www.fnac.es/search/?query={query}",
        manual=True,
    ),
    Store(
        "elcorteingles",
        "El Corte Inglés",
        "https://www.elcorteingles.es/libros/buscar/?q={query}",
        manual=True,
    ),
    Store(
        "googlebooks",
        "Google Books",
        "https://www.google.com/search?tbm=bks&q={query}",
        manual=True,
    ),
)

STORE_STATUS_LABELS = {
    "found": "✓ Encontrado",
    "not_found": "· Sin resultados",
    "manual": "? Comprobar en la web",
    "link": "→ Solo enlace",
    "error": "! No se pudo comprobar",
}


@dataclass
class StoreLink:
    """Enlace de búsqueda de un libro dentro de una librería."""

    store: Store
    url: str


@dataclass
class StoreResult:
    """Resultado de comprobar una librería."""

    link: StoreLink
    status: str
    detail: str = ""

    @property
    def label(self) -> str:
        return STORE_STATUS_LABELS.get(self.status, self.status)


def isbn_digits(value: str) -> str:
    """Devuelve el ISBN sin guiones, espacios ni otros separadores."""
    return re.sub(r"[^0-9Xx]", "", value or "").upper()


def store_query(book: Book) -> str:
    """Término de búsqueda: el ISBN si existe; si no, título y autoría."""
    isbn = isbn_digits(book.isbn)
    if isbn:
        return isbn
    authors = book.authors_text if book.authors else ""
    return " ".join(part for part in (book.title, authors) if part).strip()


def store_links(book: Book) -> list[StoreLink]:
    """Enlaces de búsqueda del libro en cada librería."""
    query = urllib.parse.quote_plus(store_query(book))
    links: list[StoreLink] = []
    for store in STORES:
        if store.template == "{buy}":
            url = book.buy_link
        else:
            url = store.template.format(query=query)
        if url:
            links.append(StoreLink(store, url))
    return links


def _store_fetch(url: str, timeout: float = 12.0) -> tuple[int, str]:
    """Descarga una página sin reintentos y conserva el código HTTP."""
    request = urllib.request.Request(
        url,
        headers={
            "User-Agent": USER_AGENT,
            "Accept": "text/html,application/xhtml+xml;q=0.9,*/*;q=0.8",
            "Accept-Language": "es-ES,es;q=0.9,en;q=0.7",
        },
    )
    try:
        with urllib.request.urlopen(request, timeout=timeout) as response:
            charset = response.headers.get_content_charset() or "utf-8"
            return response.status, response.read().decode(charset, errors="replace")
    except urllib.error.HTTPError as exc:
        return exc.code, ""
    except Exception as exc:  # noqa: BLE001
        raise RuntimeError(str(exc)) from exc


def _visible_text(html_text: str) -> str:
    """Texto visible de una página, sin etiquetas ni scripts."""
    text = re.sub(r"(?is)<(script|style)\b.*?</\1>", " ", html_text)
    text = re.sub(r"(?s)<[^>]+>", " ", text)
    return re.sub(r"\s+", " ", _html.unescape(text)).strip()


def _title_matches(book_title: str, page_text: str) -> bool:
    """Comprueba si el título aparece en el texto de la página."""
    title = normalize(book_title)
    page = normalize(page_text)
    if not title or len(title) < 4:
        return False
    if title in page:
        return True
    if len(title) >= 12:
        probe = title[: max(12, min(40, len(title)))]
        return probe in page
    return False


def check_store(
    book: Book,
    link: StoreLink,
    timeout: float = 12.0,
    fetch=None,
) -> StoreResult:
    """Comprueba si la librería muestra el libro en su buscador."""
    if link.store.key == "libroscc":
        return StoreResult(link, "found", "enlace oficial de la editorial")
    fetcher = fetch or _store_fetch
    try:
        status, page = fetcher(link.url, timeout)
    except Exception as exc:  # noqa: BLE001
        state = "manual" if link.store.manual else "error"
        return StoreResult(link, state, str(exc))
    if status >= 400:
        state = "manual" if link.store.manual else "error"
        return StoreResult(link, state, f"HTTP {status}")
    if _title_matches(book.title, _visible_text(page)):
        return StoreResult(link, "found", "título localizado en la búsqueda")
    if link.store.manual:
        return StoreResult(link, "manual", "requiere abrir la web")
    return StoreResult(link, "not_found", "sin resultados visibles")


def check_stores(
    book: Book,
    timeout: float = 12.0,
    workers: int = 6,
    fetch=None,
    verify: bool = True,
) -> list[StoreResult]:
    """Comprueba todas las librerías en paralelo, conservando el orden."""
    links = store_links(book)
    if not verify:
        return [
            StoreResult(link, "found", "enlace oficial de la editorial")
            if link.store.key == "libroscc"
            else StoreResult(link, "link", "sin comprobar")
            for link in links
        ]
    fetcher = fetch or _store_fetch
    with concurrent.futures.ThreadPoolExecutor(max_workers=workers) as pool:
        return list(
            pool.map(lambda link: check_store(book, link, timeout, fetcher), links)
        )


def print_stores(book: Book, results: Sequence[StoreResult]) -> None:
    """Muestra las librerías y su estado."""
    print()
    print(f"Librerías online para «{book.title}»")
    isbn = isbn_digits(book.isbn)
    if isbn:
        print(f"ISBN {isbn}")
    print("-" * 72)
    for index, result in enumerate(results, start=1):
        print(f"[{index}] {result.link.store.name} — {result.label}")
        print(f"    {result.link.url}")
        if result.detail and result.status not in {"found", "not_found"}:
            print(f"    ({result.detail})")
    found = sum(1 for result in results if result.status == "found")
    print("-" * 72)
    print(
        f"{found} de {len(results)} librerías muestran el libro en su buscador. "
        "Confirma siempre precio, edición y disponibilidad en la tienda."
    )


def _open_url(url: str, label: str = "") -> bool:
    if not url:
        print("No hay enlace disponible.", file=sys.stderr)
        return False
    print(f"Abriendo {label or 'enlace'}: {url}")
    try:
        return bool(webbrowser.open(url))
    except Exception as exc:  # noqa: BLE001
        print(f"No se pudo abrir el navegador: {exc}", file=sys.stderr)
        return False


def open_store_prompt(results: Sequence[StoreResult]) -> None:
    """Permite abrir en el navegador una o varias librerías."""
    if not results:
        return
    while True:
        try:
            raw = input(
                "Abre una librería por número, «a» para todas o 0 para volver: "
            ).strip()
        except (EOFError, KeyboardInterrupt):
            print()
            return
        choice = raw.casefold()
        if choice in {"0", ""}:
            return
        if choice in {"a", "todas", "all"}:
            opened = 0
            for result in results:
                if result.status in {"found", "manual"}:
                    opened += int(_open_url(result.link.url, result.link.store.name))
            if not opened:
                print("No hay enlaces que abrir.")
            return
        try:
            index = int(raw)
            if index < 1 or index > len(results):
                raise ValueError
        except ValueError:
            print("Número no válido.")
            continue
        result = results[index - 1]
        _open_url(result.link.url, result.link.store.name)
        return


# ---------------------------------------------------------------------------
# Autocomprobación
# ---------------------------------------------------------------------------


def _sample_book() -> Book:
    return Book(
        slug="El-ministerio-de-libros",
        title="El ministerio de los libros",
        authors=["Alycia Alba"],
        cover="",
        year=2026,
        collection="Narrativa Juvenil",
        classification="FANTASÍA",
        pages=508,
        isbn="9791387817220",
        synopsis=(
            "¿Alguna vez te has preguntado de dónde nacen los libros? "
            "No son solo papel y tinta: cada uno es una ventana, una puerta, un espejo."
        ),
        review="“Cuando la literatura agoniza, comienza la mayor de las aventuras.”",
        price="21,95 €",
        buy_url="https://libros.cc/El-ministerio-de-libros.htm?isbn=9791387817220",
        binding="Tapa Blanda",
        size="152 × 228 mm",
    )


def run_selftest() -> int:
    failures: list[str] = []
    with tempfile.TemporaryDirectory(prefix="momo5000-") as temp:
        folder = Path(temp)
        book = _sample_book()
        try:
            paths = save_book(book, "all", folder)
            for path in paths:
                if not path.exists() or path.stat().st_size < 200:
                    failures.append(f"Archivo vacío o demasiado pequeño: {path.name}")
            pdf = folder / (safe_filename(book.title) + ".pdf")
            pdf_bytes = pdf.read_bytes()
            if not pdf_bytes.startswith(b"%PDF-"):
                failures.append("El PDF no tiene cabecera %PDF-")
            long_book = _sample_book()
            long_book.synopsis = "\n\n".join(
                ["Párrafo de prueba con acentos: áéíóú ñ ¿¡ € “comillas” … ×."] * 120
            )
            long_pdf = folder / "prueba_larga.pdf"
            write_pdf(long_book, long_pdf)
            page_match = re.search(rb"/Type /Pages /Kids \[.*?\] /Count (\d+)", long_pdf.read_bytes(), re.S)
            if not page_match or int(page_match.group(1)) < 2:
                failures.append("El PDF largo no se ha dividido en varias páginas")
            docx = folder / (safe_filename(book.title) + ".docx")
            with zipfile.ZipFile(docx) as archive:
                if "word/document.xml" not in archive.namelist():
                    failures.append("El DOCX no contiene word/document.xml")
            odt = folder / (safe_filename(book.title) + ".odt")
            with zipfile.ZipFile(odt) as archive:
                if archive.namelist()[0] != "mimetype":
                    failures.append("El ODT no tiene mimetype como primera entrada")
                elif archive.read("mimetype") != b"application/vnd.oasis.opendocument.text":
                    failures.append("El mimetype del ODT no es correcto")
                if "content.xml" not in archive.namelist():
                    failures.append("El ODT no contiene content.xml")
        except Exception as exc:  # noqa: BLE001
            failures.append(f"Error generando documentos: {exc}")

    try:
        books = load_catalog(force_refresh=True)
        if len(books) < 100:
            failures.append(f"Catálogo inesperadamente pequeño: {len(books)} libros")
        results = search_books(books, "ministerio", limit=5)
        if not any("ministerio" in normalize(item.title) for item in results):
            failures.append("La búsqueda en vivo de 'ministerio' no devolvió el libro esperado")
        if results:
            detail = fetch_detail(results[0])
            if not detail.isbn or not detail.buy_link:
                failures.append("La ficha de detalle no incluye ISBN o enlace de compra")
    except Exception as exc:  # noqa: BLE001
        failures.append(f"Error comprobando la web: {exc}")

    if failures:
        print("AUTOCOMPROBACIÓN: FALLÓ", file=sys.stderr)
        for failure in failures:
            print(" - " + failure, file=sys.stderr)
        return 1
    print("AUTOCOMPROBACIÓN: OK (documentos PDF/DOCX/ODT y web de Mr. Momo)")
    return 0


# ---------------------------------------------------------------------------
# CLI
# ---------------------------------------------------------------------------


def build_parser() -> argparse.ArgumentParser:
    parser = argparse.ArgumentParser(
        prog=APP_NAME,
        description=(
            "Busca libros en www.mrmomo.es, guarda su ficha en PDF, DOCX u ODT "
            "y compáralos en las principales librerías online."
        ),
        formatter_class=argparse.RawDescriptionHelpFormatter,
        epilog=(
            "Ejemplos:\n"
            '  python3 "buscador de libros del sr momo 5000.py"\n'
            '  python3 "buscador de libros del sr momo 5000.py" -q "momo"\n'
            '  python3 "buscador de libros del sr momo 5000.py" -q "ministerio" -s 1 -f all\n'
            '  python3 "buscador de libros del sr momo 5000.py" -q "9788410156272" -s 1 --buy\n'
            '  python3 "buscador de libros del sr momo 5000.py" -q "ministerio" -s 1 --stores\n'
        ),
    )
    parser.add_argument("-q", "--query", help="palabra, título, autor o ISBN a buscar")
    parser.add_argument(
        "-f",
        "--format",
        choices=["pdf", "docx", "odt", "all"],
        help="guarda la ficha en PDF, DOCX, ODT o en los tres formatos",
    )
    parser.add_argument(
        "-s", "--select", type=int, metavar="N", help="número de resultado (1, 2, 3...)"
    )
    parser.add_argument(
        "-o", "--output", default="documentos", help="carpeta de salida (por defecto: documentos)"
    )
    parser.add_argument("--limit", type=int, default=DEFAULT_LIMIT, help="máximo de resultados")
    parser.add_argument("--buy", action="store_true", help="abre el enlace de compra del libro")
    parser.add_argument(
        "--stores",
        "--tiendas",
        dest="stores",
        action="store_true",
        help="busca el libro en otras librerías online (además de libros.cc)",
    )
    parser.add_argument(
        "--no-check",
        action="store_true",
        help="con --stores, muestra los enlaces sin comprobar la disponibilidad",
    )
    parser.add_argument("--refresh", action="store_true", help="ignora la caché del catálogo")
    parser.add_argument("--selftest", action="store_true", help="ejecuta una autocomprobación")
    parser.add_argument("--version", action="version", version=f"{APP_NAME} {APP_VERSION}")
    return parser


def interactive(books: Sequence[Book], output_dir: Path) -> int:
    print(f"\n{APP_NAME} v{APP_VERSION}")
    print("Catálogo cargado. Escribe una palabra, título, autor o ISBN.")
    print("Comandos: /q para salir.\n")
    while True:
        try:
            query = input("Buscar: ").strip()
        except (EOFError, KeyboardInterrupt):
            print()
            return 0
        if query.casefold() in {"/q", "q", "salir", "exit"}:
            return 0
        if not query:
            continue
        results = search_books(books, query, limit=DEFAULT_LIMIT)
        if not results:
            print("No se han encontrado libros. Prueba con otra palabra.\n")
            continue
        print()
        for index, book in enumerate(results, start=1):
            print_book(book, index)
        print("\n0. Nueva búsqueda")
        try:
            raw = input("Elige un número: ").strip()
        except (EOFError, KeyboardInterrupt):
            print()
            return 0
        if raw in {"0", ""}:
            continue
        try:
            selected = int(raw)
            if selected < 1 or selected > len(results):
                raise ValueError
        except ValueError:
            print("Número no válido.\n")
            continue
        book = results[selected - 1]
        print("\nCargando ficha...")
        try:
            book = fetch_detail(book)
        except Exception as exc:  # noqa: BLE001
            print(f"Aviso: no se pudo cargar la ficha completa ({exc}).")
        print_detail(book)
        while True:
            print("\n1. Guardar en PDF")
            print("2. Guardar en DOCX")
            print("3. Guardar en ODT")
            print("4. Guardar en los tres formatos")
            print("5. Comprar el libro (abrir enlace oficial)")
            print("6. Buscar en más librerías (dónde comprarlo)")
            print("0. Volver")
            try:
                option = input("Opción: ").strip()
            except (EOFError, KeyboardInterrupt):
                print()
                return 0
            if option == "0":
                break
            if option == "5":
                open_buy(book)
                continue
            if option == "6":
                print("\nComprobando librerías online...")
                results = check_stores(book)
                print_stores(book, results)
                open_store_prompt(results)
                continue
            if option in {"1", "2", "3", "4"}:
                fmt = {"1": "pdf", "2": "docx", "3": "odt", "4": "all"}[option]
                try:
                    paths = save_book(book, fmt, output_dir)
                    print("Guardado:")
                    for path in paths:
                        print(f"  {path.resolve()}")
                except Exception as exc:  # noqa: BLE001
                    print(f"Error al guardar: {exc}", file=sys.stderr)
                continue
            print("Opción no válida.")


def main(argv: Sequence[str] | None = None) -> int:
    if hasattr(sys.stdout, "reconfigure"):
        try:
            sys.stdout.reconfigure(encoding="utf-8")
            sys.stderr.reconfigure(encoding="utf-8")
        except Exception:  # noqa: BLE001
            pass
    parser = build_parser()
    args = parser.parse_args(argv)
    if args.selftest:
        return run_selftest()

    output_dir = Path(args.output).expanduser()
    try:
        books = load_catalog(force_refresh=args.refresh)
    except Exception as exc:  # noqa: BLE001
        print(f"Error al cargar el catálogo: {exc}", file=sys.stderr)
        return 1

    if not args.query:
        return interactive(books, output_dir)

    results = search_books(books, args.query, limit=max(1, args.limit))
    if not results:
        print(f"No se han encontrado libros para «{args.query}».", file=sys.stderr)
        return 2

    if args.select is None and not args.format and not args.buy and not args.stores:
        print(f"Resultados para «{args.query}» ({len(results)}):\n")
        for index, book in enumerate(results, start=1):
            print_book(book, index)
        print("\nUsa --select N y --format pdf|docx|odt|all para guardar la ficha.")
        print("Usa --buy para abrir el enlace de compra.")
        print("Usa --stores para buscar el libro en otras librerías online.")
        return 0

    selected = args.select if args.select is not None else 1
    if selected < 1 or selected > len(results):
        print(
            f"El número seleccionado debe estar entre 1 y {len(results)}.", file=sys.stderr
        )
        return 1
    book = results[selected - 1]
    try:
        book = fetch_detail(book)
    except Exception as exc:  # noqa: BLE001
        print(f"Aviso: no se pudo cargar la ficha completa ({exc}).", file=sys.stderr)

    print_detail(book)
    if args.format:
        try:
            paths = save_book(book, args.format, output_dir)
        except Exception as exc:  # noqa: BLE001
            print(f"Error al guardar la ficha: {exc}", file=sys.stderr)
            return 1
        print("\nDocumentos guardados:")
        for path in paths:
            print(f"  {path.resolve()}")
    if args.stores:
        if args.no_check:
            results = check_stores(book, verify=False)
        else:
            print("\nComprobando librerías online...")
            results = check_stores(book)
        print_stores(book, results)
    if args.buy:
        open_buy(book)
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
