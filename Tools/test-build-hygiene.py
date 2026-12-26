"""Small offline fixtures; no Unity or Xcode execution."""
import importlib.util
from pathlib import Path
import plistlib
import tempfile
import unittest
from unittest.mock import patch

spec = importlib.util.spec_from_file_location("hygiene", Path(__file__).with_name("build-hygiene.py"))
hygiene = importlib.util.module_from_spec(spec)
spec.loader.exec_module(hygiene)


class HygieneTests(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.root = Path(self.temp.name).resolve()

    def make_app(self, edition, version):
        identity = "games.deege.cyber.demo" if edition == "Demo" else "com.Unity-Technologies.URP-Blank"
        app = self.root / f"Builds/Mac/Terms of Survival {edition} v{version}.app"
        (app / "Contents/MacOS").mkdir(parents=True)
        (app / "Contents/MacOS/test").write_bytes(b"x")
        (app / "Contents/Info.plist").write_bytes(plistlib.dumps({
            "CFBundleIdentifier": identity, "CFBundleExecutable": "test", "CFBundleShortVersionString": version
        }))
        return app

    def test_numeric_retention_and_inactivity(self):
        old = self.make_app("QA", "0.8.8")
        self.make_app("QA", "0.8.9")
        self.make_app("QA", "0.8.10")
        self.make_app("Demo", "0.8.8")
        with patch.object(hygiene, "inactive", return_value=True):
            hygiene.prune_mac(self.root, False)
            self.assertTrue(old.exists())
        with patch.object(hygiene, "inactive", return_value=False):
            hygiene.prune_mac(self.root, True)
            self.assertTrue(old.exists())
        with patch.object(hygiene, "inactive", side_effect=lambda path: path != old):
            hygiene.prune_mac(self.root, True)
            self.assertTrue(old.exists())
        with patch.object(hygiene, "inactive", return_value=True):
            hygiene.prune_mac(self.root, True)
            self.assertFalse(old.exists())
        self.assertEqual(len(list((self.root / "Builds/Mac").glob("*.app"))), 3)

    def test_xcode_preserves_failure_and_product(self):
        derived = self.root / "Derived"
        cache = derived / "Build/Intermediates.noindex"
        cache.mkdir(parents=True)
        app = derived / "Build/Products/Release-iphoneos/Test.app"
        app.mkdir(parents=True)
        (app / "Info.plist").write_bytes(plistlib.dumps({
            "CFBundleIdentifier": "games.deege.cyber.qa", "CFBundleExecutable": "test"
        }))
        (app / "test").write_bytes(b"x")
        with patch.object(hygiene, "inactive", return_value=True):
            hygiene.finish_xcode(derived, 1)
            self.assertTrue(cache.exists())
            hygiene.finish_xcode(derived, 0)
            self.assertFalse(cache.exists())
        self.assertTrue((app / "test").exists())


if __name__ == "__main__":
    unittest.main()
