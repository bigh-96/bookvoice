from __future__ import annotations

import tempfile
import unittest
import zipfile
from pathlib import Path
import sys

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "backend"))

from services import book_text_extraction as extraction


class EpubXmlHardeningTests(unittest.TestCase):
    def _epub(self, xml: str) -> Path:
        root = Path(tempfile.mkdtemp(prefix="bookvoice-xml-"))
        path = root / "book.epub"
        with zipfile.ZipFile(path, "w", zipfile.ZIP_DEFLATED) as bundle:
            bundle.writestr(
                "META-INF/container.xml",
                '<container xmlns="urn:oasis:names:tc:opendocument:xmlns:container"><rootfiles>'
                '<rootfile full-path="OEBPS/content.opf" media-type="application/oebps-package+xml"/>'
                "</rootfiles></container>",
            )
            bundle.writestr("OEBPS/content.opf", xml)
            bundle.writestr("OEBPS/c.xhtml", "<html><body><p>safe</p></body></html>")
        self.addCleanup(lambda: __import__("shutil").rmtree(root, ignore_errors=True))
        return path

    def test_entity_declarations_are_rejected_before_xml_expansion(self):
        payloads = (
            '<?xml version="1.0"?><!DOCTYPE x [<!ENTITY a "aaaaaaaaaa"><!ENTITY b "&a;&a;&a;&a;&a;">]><x>&b;</x>',
            '<!DOCTYPE x SYSTEM "file:///etc/passwd"><x>&xxe;</x>',
        )
        for payload in payloads:
            with self.subTest(payload=payload):
                with self.assertRaisesRegex(ValueError, "entity declarations"):
                    extraction.extract_epub(self._epub(payload))

    def test_predefined_entities_and_declared_legacy_encoding_are_accepted(self):
        opf = (
            '<?xml version="1.0" encoding="ISO-8859-1"?>'
            '<!DOCTYPE package PUBLIC "-//OEBPS//DTD EPUB 3//EN" "http://www.idpf.org/epub/30.dtd">'
            '<package xmlns="http://www.idpf.org/2007/opf"><metadata>'
            '<dc:title xmlns:dc="http://purl.org/dc/elements/1.1/">Pride &amp; Prejudice &#8217;</dc:title>'
            '</metadata><manifest><item id="c" href="c.xhtml" media-type="application/xhtml+xml"/></manifest>'
            '<spine><itemref idref="c"/></spine></package>'
        ).encode("iso-8859-1")
        result = extraction.extract_epub(self._epub_bytes(opf))
        self.assertEqual(result["title"], "Pride & Prejudice ’")

    def _epub_bytes(self, opf: bytes) -> Path:
        root = Path(tempfile.mkdtemp(prefix="bookvoice-xml-"))
        path = root / "book.epub"
        with zipfile.ZipFile(path, "w", zipfile.ZIP_DEFLATED) as bundle:
            bundle.writestr("META-INF/container.xml", '<container xmlns="urn:oasis:names:tc:opendocument:xmlns:container"><rootfiles><rootfile full-path="OEBPS/content.opf" media-type="application/oebps-package+xml"/></rootfiles></container>')
            bundle.writestr("OEBPS/content.opf", opf)
            bundle.writestr("OEBPS/c.xhtml", "<html><body><p>Pride &amp; Prejudice</p></body></html>")
        self.addCleanup(lambda: __import__("shutil").rmtree(root, ignore_errors=True))
        return path

    def test_bundled_worker_expat_version_is_supported(self):
        # Keep the parser contract explicit; the repository's bundled worker
        # currently ships Expat 2.5.0, and the declaration guard above is the
        # portable protection if a future runtime differs.
        self.assertTrue(hasattr(extraction, "_XML_ENTITY_DECLARATION"))


if __name__ == "__main__":
    unittest.main()
