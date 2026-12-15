"""本地补丁模式拒绝未授权叠加，保留原有正式及预验边界。"""

from hashlib import sha1
import importlib.util
import json
from pathlib import Path
import sys
from tempfile import TemporaryDirectory
from types import SimpleNamespace
import unittest
from unittest.mock import patch

NUPKG = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(NUPKG))
import next_major_servicing as local

spec = importlib.util.spec_from_file_location("pack", NUPKG / "pack-next-major.py")
pack = importlib.util.module_from_spec(spec)
spec.loader.exec_module(pack)


class LocalTests(unittest.TestCase):
    def setUp(self):
        self.root = Path(self.enterContext(TemporaryDirectory())).resolve()

    def test_reject_input_drift_and_link(self):
        file = self.root / "input"
        file.write_text("{}")
        with self.assertRaisesRegex(ValueError, "输入摘要"):
            local.local_pack(pack.Pack, SimpleNamespace(servicing_input=file, input_sha256="0" * 64))
        link = self.root / "alias"
        link.symlink_to(file)
        with self.assertRaisesRegex(ValueError, "链接"):
            local.exact(link)

    def test_mapping_retains_reuse_and_rejects_wrong_batch(self):
        version = local.VERSION + ".servicing.20261214.2"
        row = {"dependencies": {"Du.Abp": "[old]", "Du.AutoMapper": "[14.0.1]"}}
        data = json.dumps({"candidatePackages": {"Du.Abp.AutoMapper": row}}).encode()
        with patch.object(local, "ARCHIVE", local.checksum(data)):
            plan = local.mapping(data, version)
            adapter = plan["candidatePackages"]["Du.Abp.AutoMapper"]
            self.assertEqual(adapter["dependencies"], {"Du.Abp": f"[{version}]", "Du.AutoMapper": "[14.0.1]"})
            with self.assertRaisesRegex(ValueError, "格式"):
                local.mapping(data, local.VERSION)
            with self.assertRaisesRegex(ValueError, "原映射"):
                local.mapping(data + b" ", version)

    def snapshot(self, name, *, actual=b"tracked", overlay=False, drift_tool=False):
        blob = b"tracked"
        oid = sha1(b"blob 7\0" + blob).hexdigest()
        tree = f"100644 blob {oid}\t{name}\0".encode()
        batch = f"{oid} blob 7\n".encode() + blob + b"\n"
        inventory = {name: [local.checksum(blob), local.checksum(b"overlay" if overlay else blob)]}
        tools = dict.fromkeys(local.TOOLS, local.checksum(blob))
        for key in (*tools, name):
            path = self.root / key
            path.parent.mkdir(exist_ok=True, parents=True)
            path.write_bytes(actual if key == name else blob)
        if drift_tool:
            (self.root / local.TOOLS[0]).write_bytes(b"modified")
        with patch.object(local, "ROOT", self.root), patch.object(local, "git", side_effect=[tree, batch]):
            local.snapshot(self.root / "out", inventory, tools)
        return (self.root / "out" / name).read_bytes()

    def test_snapshot_rejects_source_overlay(self):
        with self.assertRaisesRegex(ValueError, "不允许叠加"):
            self.snapshot("src/Class.cs", overlay=True)

    def test_unchanged_source_and_build_inputs_cannot_drift(self):
        for name in ("src/Class.cs", "src/Module.csproj", "common.props", "nupkg/abp_nupkg.png"):
            with self.subTest(name=name), self.assertRaisesRegex(ValueError, "构建输入漂移"):
                self.snapshot(name, actual=b"modified")

    def test_package_props_cannot_be_overlaid_or_drift(self):
        with self.assertRaisesRegex(ValueError, "不允许叠加"):
            self.snapshot("nupkg/extra.props", overlay=True)
        with self.assertRaisesRegex(ValueError, "构建输入漂移"):
            self.snapshot("nupkg/extra.props", actual=b"modified")

    def test_tool_drift_is_rejected(self):
        with self.assertRaisesRegex(ValueError, "工具漂移"):
            self.snapshot("src/Class.cs", drift_tool=True)

    def test_docs_and_unrelated_scripts_are_always_from_git(self):
        for name in ("README.md", "doc/WebSite/Introduction.md", "nupkg/README.next-major.md",
                     "nupkg/pack-zero-integrations.py", "nupkg/pack-observability.py"):
            with self.subTest(name=name), TemporaryDirectory() as folder:
                self.root = Path(folder).resolve()
                self.assertEqual(self.snapshot(name, actual=b"modified"), b"tracked")

    def test_legacy_modes_still_reject_modified_projects(self):
        self.assertEqual(pack.Pack.sqlite_version, "10.0.15")
        for preflight, reason in ((True, "预验"), (False, "干净")):
            runner = object.__new__(pack.Pack)
            runner.options = SimpleNamespace(local_preflight=preflight, commit=local.COMMIT)
            answers = [local.COMMIT, " M src/A.csproj", "src/A.csproj", ""]
            with patch.object(pack, "git", side_effect=answers), self.assertRaisesRegex(ValueError, reason):
                runner.source_proof()
