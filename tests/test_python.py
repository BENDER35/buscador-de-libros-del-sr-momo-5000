#!/usr/bin/env python3
"""Pruebas automáticas de la versión Linux (sin red salvo MOMO_LIVE=1)."""

from __future__ import annotations

import importlib.util
import os
import re
import sys
import tempfile
import unittest
import zipfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
SCRIPT = ROOT / "linux" / "buscador de libros del sr momo 5000.py"

spec = importlib.util.spec_from_file_location("momo5000", SCRIPT)
if spec is None or spec.loader is None:
    raise RuntimeError("No se pudo cargar el script de Linux")
momo = importlib.util.module_from_spec(spec)
sys.modules["momo5000"] = momo
spec.loader.exec_module(momo)


class DocumentTests(unittest.TestCase):
    def setUp(self) -> None:
        self.temp = tempfile.TemporaryDirectory(prefix="momo5000-test-")
        self.folder = Path(self.temp.name)
        self.book = momo._sample_book()

    def tearDown(self) -> None:
        self.temp.cleanup()

    def test_normalize(self) -> None:
        self.assertEqual(momo.normalize("  Árbol   ÑANDÚ "), "arbol nandu")
        self.assertEqual(momo.normalize("ISBN: 978-84"), "isbn: 978-84")

    def test_safe_filename(self) -> None:
        self.assertEqual(momo.safe_filename("El niño / ¿qué?"), "El_nino_que")
        self.assertEqual(momo.safe_filename(""), "libro")

    def test_search_is_accent_insensitive(self) -> None:
        books = [
            momo.Book(slug="a", title="El niño del bosque", authors=["Ana Pérez"]),
            momo.Book(slug="b", title="Otra historia", authors=["Luis"]),
        ]
        self.assertEqual(momo.search_books(books, "nino")[0].slug, "a")
        self.assertEqual(momo.search_books(books, "perez")[0].slug, "a")
        self.assertEqual(momo.search_books(books, "inexistente"), [])

    def test_isbn_digits(self) -> None:
        self.assertEqual(momo.isbn_digits("979-13-8781-722-0"), "9791387817220")
        self.assertEqual(momo.isbn_digits(""), "")

    def test_store_links_use_isbn(self) -> None:
        links = momo.store_links(self.book)
        self.assertGreaterEqual(len(links), 8)
        self.assertEqual(links[0].store.key, "libroscc")
        self.assertIn("isbn=9791387817220", links[0].url)
        todostuslibros = next(
            link for link in links if link.store.key == "todostuslibros"
        )
        self.assertEqual(
            todostuslibros.url,
            "https://www.todostuslibros.com/busquedas?keyword=9791387817220",
        )

    def test_store_query_falls_back_to_title(self) -> None:
        book = momo.Book(
            slug="x", title="El niño del bosque", authors=["Ana Pérez"]
        )
        self.assertEqual(momo.store_query(book), "El niño del bosque Ana Pérez")
        links = momo.store_links(book)
        self.assertTrue(
            any("El+ni%C3%B1o+del+bosque" in link.url for link in links)
        )

    def test_check_stores_with_fake_fetch(self) -> None:
        def fake_fetch(url: str, timeout: float) -> tuple[int, str]:
            if "agapea" in url:
                return 200, "<html><h1>El ministerio de los libros</h1></html>"
            if "fnac" in url:
                return 403, ""
            return 200, "<html>Sin resultados</html>"

        results = momo.check_stores(self.book, fetch=fake_fetch)
        by_key = {result.link.store.key: result for result in results}
        self.assertEqual(by_key["libroscc"].status, "found")
        self.assertEqual(by_key["agapea"].status, "found")
        self.assertEqual(by_key["fnac"].status, "manual")
        self.assertEqual(by_key["casadellibro"].status, "manual")
        self.assertEqual(by_key["iberlibro"].status, "not_found")

    def test_check_stores_without_verification(self) -> None:
        results = momo.check_stores(self.book, verify=False)
        self.assertEqual(results[0].status, "found")
        self.assertTrue(all(result.status == "link" for result in results[1:]))

    def test_pdf(self) -> None:
        path = momo.write_pdf(self.book, self.folder / "ficha.pdf")
        data = path.read_bytes()
        self.assertTrue(data.startswith(b"%PDF-"))
        self.assertIn(b"El ministerio de los libros", data)
        self.assertIn(b"/Type /Page", data)

    def test_long_pdf_has_several_pages(self) -> None:
        self.book.synopsis = "\n\n".join(["Párrafo de prueba. " * 20] * 120)
        path = momo.write_pdf(self.book, self.folder / "larga.pdf")
        match = re.search(rb"/Type /Pages /Kids \[.*?\] /Count (\d+)", path.read_bytes(), re.S)
        self.assertIsNotNone(match)
        self.assertGreaterEqual(int(match.group(1)), 2)

    def test_docx(self) -> None:
        path = momo.write_docx(self.book, self.folder / "ficha.docx")
        with zipfile.ZipFile(path) as archive:
            names = archive.namelist()
            self.assertIn("word/document.xml", names)
            self.assertIn("word/styles.xml", names)
            self.assertIn("El ministerio de los libros", archive.read("word/document.xml").decode())

    def test_odt(self) -> None:
        path = momo.write_odt(self.book, self.folder / "ficha.odt")
        with zipfile.ZipFile(path) as archive:
            self.assertEqual(archive.namelist()[0], "mimetype")
            self.assertEqual(
                archive.read("mimetype"), b"application/vnd.oasis.opendocument.text"
            )
            self.assertIn("content.xml", archive.namelist())
            info = archive.getinfo("mimetype")
            self.assertEqual(info.compress_type, zipfile.ZIP_STORED)

    def test_save_all(self) -> None:
        paths = momo.save_book(self.book, "all", self.folder / "salida")
        self.assertEqual({path.suffix for path in paths}, {".pdf", ".docx", ".odt"})
        for path in paths:
            self.assertGreater(path.stat().st_size, 200)

    @unittest.skipUnless(os.environ.get("MOMO_LIVE") == "1", "requiere MOMO_LIVE=1")
    def test_live_catalog_and_detail(self) -> None:
        books = momo.load_catalog(force_refresh=True)
        self.assertGreater(len(books), 1000)
        results = momo.search_books(books, "ministerio", limit=5)
        self.assertTrue(any("ministerio" in momo.normalize(book.title) for book in results))
        detail = momo.fetch_detail(results[0])
        self.assertTrue(detail.isbn)
        self.assertTrue(detail.buy_link.startswith("https://libros.cc/"))


if __name__ == "__main__":
    unittest.main(verbosity=2)
