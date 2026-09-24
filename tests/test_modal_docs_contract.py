from __future__ import annotations

import unittest
from pathlib import Path


class ModalDocsContractTests(unittest.TestCase):
    def test_docs_do_not_claim_remote_modal_generation(self):
        text = (Path(__file__).resolve().parents[1] / "deploy" / "README.md").read_text(encoding="utf-8")
        forbidden = ("remote worker", "remote execution", "process boundary", "GPU worker")
        for phrase in forbidden:
            self.assertNotIn(phrase, text.lower(), phrase)
        self.assertIn("local gateway", text.lower())


if __name__ == "__main__":
    unittest.main()
