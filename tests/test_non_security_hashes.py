from __future__ import annotations

import tempfile
import unittest
from pathlib import Path

import sys

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "backend"))
import build_msi
from services import voice_profile_service


class NonSecurityHashTests(unittest.TestCase):
    def test_voice_name_hash_id_is_unchanged(self):
        with tempfile.TemporaryDirectory() as temp:
            import os

            previous = os.environ.get("VOICE_DATA_DIR")
            os.environ["VOICE_DATA_DIR"] = temp
            try:
                first, _ = voice_profile_service._safe_name("Aria")
                (Path(temp) / f"{first}.wav").write_bytes(b"occupied")
                second, _ = voice_profile_service._safe_name("Aria")
            finally:
                if previous is None:
                    os.environ.pop("VOICE_DATA_DIR", None)
        self.assertEqual(first, "aria")
        self.assertEqual(second, "aria-eac677dd")

    def test_msi_id_helpers_remain_stable(self):
        self.assertEqual(build_msi.component_id("a.txt", 2), "cmp_e63015ab5d42b41b")
        self.assertEqual(build_msi.file_id("a.txt"), "file_cfc7b4885384957a")
        self.assertEqual(build_msi.dir_id("assets"), "dir_3685e330ec52")


if __name__ == "__main__":
    unittest.main()
