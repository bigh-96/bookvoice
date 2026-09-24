from __future__ import annotations

import tempfile
import unittest
import zipfile
from pathlib import Path

import sys

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "backend"))
from services import book_text_extraction as extraction


class EpubBudgetTests(unittest.TestCase):
    def test_repeated_spine_references_are_deduplicated_and_bounded(self):
        root = Path(tempfile.mkdtemp(prefix="bookvoice-budget-"))
        path = root / "repeat.epub"
        with zipfile.ZipFile(path, "w", zipfile.ZIP_DEFLATED) as bundle:
            bundle.writestr("META-INF/container.xml", '<container xmlns="urn:oasis:names:tc:opendocument:xmlns:container"><rootfiles><rootfile full-path="OEBPS/content.opf" media-type="application/oebps-package+xml"/></rootfiles></container>')
            bundle.writestr("OEBPS/content.opf", '<package xmlns="http://www.idpf.org/2007/opf"><manifest><item id="c" href="c.xhtml" media-type="application/xhtml+xml"/></manifest><spine>' + '<itemref idref="c"/>' * 2000 + '</spine></package>')
            bundle.writestr("OEBPS/c.xhtml", "<html><body><p>one</p></body></html>")
        result = extraction.extract_epub(path)
        self.assertEqual(len(result["chapters"]), 1)


if __name__ == "__main__":
    unittest.main()
