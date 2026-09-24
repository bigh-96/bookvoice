from __future__ import annotations

import importlib.util
import subprocess
import sys
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]


def load_script(name: str):
    path = ROOT / "scripts" / f"{name}.py"
    spec = importlib.util.spec_from_file_location(f"bookvoice_{name}", path)
    module = importlib.util.module_from_spec(spec)
    assert spec and spec.loader
    spec.loader.exec_module(module)
    return module


class ScriptHelpTests(unittest.TestCase):
    def test_simulate_app_help_and_parser(self):
        module = load_script("simulate_app")
        args = module.parse_args(["--heavy", "--port", "8123"])
        self.assertTrue(args.heavy)
        self.assertEqual(args.port, 8123)
        result = subprocess.run(
            [sys.executable, str(ROOT / "scripts" / "simulate_app.py"), "--help"],
            capture_output=True,
            text=True,
            check=False,
        )
        self.assertEqual(result.returncode, 0, result.stderr)
        self.assertIn("--heavy", result.stdout)

    def test_smoke_exe_help(self):
        result = subprocess.run(
            [sys.executable, str(ROOT / "scripts" / "smoke_exe.py"), "--help"],
            capture_output=True,
            text=True,
            check=False,
        )
        self.assertEqual(result.returncode, 0, result.stderr)
        self.assertIn("--app-dir", result.stdout)


if __name__ == "__main__":
    unittest.main()
