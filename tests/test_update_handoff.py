from __future__ import annotations

import hashlib
import os
import tempfile
import unittest
from pathlib import Path
from unittest.mock import patch

import launch


class UpdateHandoffTests(unittest.TestCase):
    def test_launcher_rejects_tampered_staged_installer(self):
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            staged = root / "updates" / "2.7.0" / "BookVoice-Launcher.exe"
            staged.parent.mkdir(parents=True)
            staged.write_bytes(b"original")
            digest = hashlib.sha256(b"original").hexdigest()
            with patch.dict(os.environ, {"DATA_DIR": temp}), patch.object(launch.subprocess, "Popen") as popen:
                payload = {"installer": str(staged), "expectedSize": 8, "expectedSha256": digest}
                staged.write_bytes(b"tampered")
                self.assertFalse(launch.start_staged_installer(payload))
            popen.assert_not_called()


if __name__ == "__main__":
    unittest.main()
