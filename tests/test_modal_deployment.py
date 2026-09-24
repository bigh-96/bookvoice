"""Modal deployment entrypoint contract tests."""
from __future__ import annotations

import importlib
import sys
import types
import unittest
from unittest.mock import patch


class _Fluent:
    def __call__(self, *args, **kwargs):
        return self

    def __getattr__(self, _name):
        return lambda *args, **kwargs: self
class _AppStub:
    def __init__(self, *args, **kwargs):
        self.args = args
        self.kwargs = kwargs

    @staticmethod
    def _decorator(*args, **kwargs):
        def decorate(fn):
            return fn
        return decorate

    function = _decorator
    concurrent = _decorator
    asgi_app = _decorator
    local_entrypoint = _decorator


class _ModalStub(types.ModuleType):
    Image = _Fluent()
    Volume = _Fluent()
    Secret = _Fluent()
    App = _AppStub
    function = _AppStub._decorator
    concurrent = _AppStub._decorator
    asgi_app = _AppStub._decorator
    local_entrypoint = _AppStub._decorator


class ModalDeploymentTests(unittest.TestCase):
    def test_web_entrypoint_starts_without_removed_remote_executor(self):
        stub = _ModalStub("modal")
        with patch.dict(sys.modules, {"modal": stub}):
            module = importlib.import_module("deploy.modal_app")
        module.APP_PATH = str(importlib.import_module("pathlib").Path(__file__).parents[1] / "backend")
        with patch.object(module, "_start_volume_committer"), patch.object(module.os, "chdir"):
            result = module.web()
        self.assertIsNotNone(result)
        self.assertFalse(hasattr(module, "remote_execution"))

if __name__ == "__main__":
    unittest.main()
