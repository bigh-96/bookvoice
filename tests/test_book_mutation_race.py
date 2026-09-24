from __future__ import annotations

import tempfile
import threading
import unittest
from unittest.mock import patch

import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "backend"))
from services import book_library_service as library


class PreparationMutationRaceTests(unittest.TestCase):
    def test_start_preparation_checks_marker_under_lock(self):
        with tempfile.TemporaryDirectory():
            entered = threading.Event()
            release = threading.Event()

            def start():
                with library._lock:
                    library._books_replacing.add("book-id")
                    entered.set()
                release.wait(1)

            thread = threading.Thread(target=start)
            thread.start()
            self.assertTrue(entered.wait(1))
            try:
                with self.assertRaisesRegex(ValueError, "replaced or deleted"):
                    library.start_preparation("book-id", None, "en")
            finally:
                release.set()
                thread.join()
                library._books_replacing.discard("book-id")


if __name__ == "__main__":
    unittest.main()
