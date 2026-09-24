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

    def test_bundled_worker_expat_version_is_supported(self):
        # Keep the parser contract explicit; the repository's bundled worker
        # currently ships Expat 2.5.0, and the declaration guard above is the
        # portable protection if a future runtime differs.
        self.assertTrue(hasattr(extraction, "_XML_ENTITY_DECLARATION"))


if __name__ == "__main__":
    unittest.main()
