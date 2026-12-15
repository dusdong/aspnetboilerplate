"""离线复核新旧批次、白名单边和错件拒绝。"""
import json
from pathlib import Path
import runpy
import sys
import tempfile
import unittest
from zipfile import ZipFile

NUPKG = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(NUPKG))
import zero_servicing as trial

build = runpy.run_path(str(NUPKG / "build-observability.py"))


class ZeroTrialTests(unittest.TestCase):
    def setUp(self):
        tmp = tempfile.TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        self.root = Path(tmp.name)

    def test_standalone_worktree_pack_is_retired(self):
        for script in ("pack-zero-extensions.py", "pack-zero-trial.py"):
            self.assertFalse((NUPKG / script).exists(), script)

    def test_only_one_edge(self):
        path = self.root / "test.csproj"
        edge = '<PackageReference Include="Du.Abp" Version="[10.5.4]" />'
        for count in (0, 2):
            path.write_text(edge * count)
            with self.assertRaises(ValueError):
                trial.update_edge(path, "Abp", "10.5.4", "10.6.0-preview.1")
            self.assertEqual(path.read_text(), edge * count)
        path.write_text(edge)
        trial.update_edge(path, "Abp", "10.5.4", "10.6.0-preview.1")
        self.assertEqual(path.read_text(), edge.replace("10.5.4", "10.6.0-preview.1"))

    def test_changed_private_props(self):
        path = self.root / "FrameworkExtensionCandidate.props"
        path.write_text('<PackageReference Include="Du.Abp.Zero.Common" Version="[10.5.4]" />')
        with self.assertRaises(ValueError):
            trial.update_edge(path, "Abp.Zero.Common", "10.5.4", "10.6.0-preview.1")

    def test_mirror_requires_signed_files(self):
        with self.assertRaises(ValueError):
            trial.mirror_check(self.root)
        for name in trial.SIGNED:
            with ZipFile(self.root / name, "w") as z:
                z.writestr("fake.nuspec", "<package><metadata><id>Du.Abp</id></metadata></package>")
        with self.assertRaises(ValueError):
            trial.mirror_check(self.root)

    def test_obs_web_common(self):
        path = self.root / "assets.json"
        for framework, core, web in ((None, "10.5.4", "10.5.1"),
                                     ("10.6.0-preview.1", "10.6.0-preview.1", "10.6.0-preview.1")):
            targets = {"Du.Abp.Serilog/1.0.0": {"type": "project"}}
            for name, value in (("Abp", core), ("Abp.AspNetCore", core), ("Abp.Web.Common", web)):
                targets[f"Du.{name}/{value}"] = {"type": "package"}
            path.write_text(json.dumps({"targets": {"net10.0": targets}}))
            build["verify"](path, "Du", {"Serilog"}, framework=framework)
            with self.assertRaises(ValueError):
                build["verify"](path, "Du", {"Serilog"}, framework="10.6.0-preview.2")

    def test_no_cross_batch_or_missing_packages(self):
        items = {}
        version = "0.2.0-preview.z106.1"
        feed = self.root / "feed"
        feed.mkdir()
        for name in (*trial.MODULES, "Abp.Legacy.AutoMapper"):
            path = feed / f"Du.{name}.{version}.nupkg"
            assembly = name if name in trial.MODULES else "Abp.AutoMapper"
            asset = f"lib/net10.0/{assembly}.dll"
            with ZipFile(path, "w") as z:
                z.writestr("package.nuspec", f"<package><metadata><id>Du.{name}</id>"
                                            f"<version>{version}</version></metadata></package>")
                if assembly == "Abp.AutoMapper":
                    z.writestr("LICENSE.md", "license")
                    z.writestr("UPSTREAM.md", "origin")
                z.writestr(asset, name)
            items[name] = dict(file=path.name, sha256=trial.checksum(path.read_bytes()), asset=asset,
                               assetSha256=trial.checksum(name.encode()))
        receipt = self.root / "receipt.json"
        original = json.dumps(dict(version=version, packages=items)).encode()
        receipt.write_bytes(original)
        digest = trial.checksum(original)
        trial.verify_feed(feed, receipt, digest)
        for replacement in ("Abp.AutoMapper", "abp.automapper"):
            packages = dict(items)
            packages[replacement] = packages.pop("Abp.Legacy.AutoMapper")
            wrong = json.dumps(dict(version=version, packages=packages)).encode()
            receipt.write_bytes(wrong)
            with self.subTest(name=replacement), self.assertRaisesRegex(ValueError, "清单"):
                trial.verify_feed(feed, receipt, trial.checksum(wrong))
        receipt.write_bytes(original + b" ")
        with self.assertRaisesRegex(ValueError, "摘要"):
            trial.verify_feed(feed, receipt, digest)
        receipt.write_bytes(original)
        path.write_bytes(b"old")
        with self.assertRaisesRegex(ValueError, "摘要"):
            trial.verify_feed(feed, receipt, digest)
        path.rename(path.with_suffix(".old"))
        with self.assertRaisesRegex(ValueError, "清单"):
            trial.verify_feed(feed, receipt, digest)


if __name__ == "__main__":
    unittest.main()
