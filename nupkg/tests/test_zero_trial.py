"""离线复核新旧批次、白名单边和错件拒绝。"""
import json
from pathlib import Path
import runpy
import tempfile
import unittest
from zipfile import ZipFile

trial = runpy.run_path(str(Path(__file__).resolve().parents[1] / "pack-zero-trial.py"))


class ZeroTrialTests(unittest.TestCase):
    def setUp(self):
        tmp = tempfile.TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        self.root = Path(tmp.name)

    def test_only_one_edge(self):
        path = self.root / "test.csproj"
        edge = '<PackageReference Include="Du.Abp" Version="[10.5.4]" />'
        for count in (0, 2):
            path.write_text(edge * count)
            with self.assertRaises(ValueError):
                trial["replace_edge"](path, "Abp", "10.5.4")
            self.assertEqual(path.read_text(), edge * count)
        path.write_text(edge)
        trial["replace_edge"](path, "Abp", "10.5.4")
        self.assertEqual(path.read_text(), edge.replace("10.5.4", "10.6.0-preview.1"))

    def test_changed_private_props(self):
        path = self.root / "FrameworkExtensionCandidate.props"
        path.write_text('<PackageReference Include="Du.Abp.Zero.Common" Version="[10.5.4]" />')
        with self.assertRaises(ValueError):
            trial["replace_edge"](path, "Abp.Zero.Common", "10.5.4")

    def test_mirror_requires_signed_files(self):
        with self.assertRaises(ValueError):
            trial["mirror_check"](self.root)
        for name in trial["SIGNED"]:
            with ZipFile(self.root / name, "w") as z:
                z.writestr("fake.nuspec", "<package><metadata><id>Du.Abp</id></metadata></package>")
        with self.assertRaises(ValueError):
            trial["mirror_check"](self.root)

    def test_obs_web_common(self):
        path = self.root / "assets.json"
        for framework, core, web in ((None, "10.5.4", "10.5.1"),
                                     ("10.6.0-preview.1", "10.6.0-preview.1", "10.6.0-preview.1")):
            targets = {"Du.Abp.Serilog/1.0.0": {"type": "project"}}
            for name, value in (("Abp", core), ("Abp.AspNetCore", core), ("Abp.Web.Common", web)):
                targets[f"Du.{name}/{value}"] = {"type": "package"}
            path.write_text(json.dumps({"targets": {"net10.0": targets}}))
            trial["build"].verify(path, "Du", {"Serilog"}, framework=framework)
            with self.assertRaises(ValueError):
                trial["build"].verify(path, "Du", {"Serilog"}, framework="10.6.0-preview.2")

    def test_no_cross_batch_or_missing_packages(self):
        items = {}
        version = "0.2.0-preview.z106.1"
        for name in trial["MODULES"]:
            path = self.root / f"Du.{name}.{version}.nupkg"
            asset = f"lib/net10.0/{name}.dll"
            with ZipFile(path, "w") as z:
                z.writestr(asset, name)
            items[name] = dict(file=path.name, sha256=trial["sha"](path), asset=asset,
                               assetSha256=trial["obs"].digest(name.encode()))
        receipt = dict(version=version, packages=items)
        trial["verify_feed"](self.root, receipt)
        path.write_bytes(b"old")
        with self.assertRaises(ValueError):
            trial["verify_feed"](self.root, receipt)
        path.rename(path.with_suffix(".old"))
        with self.assertRaises(ValueError):
            trial["verify_feed"](self.root, receipt)


if __name__ == "__main__":
    unittest.main()
