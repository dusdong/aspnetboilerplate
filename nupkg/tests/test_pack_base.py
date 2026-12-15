"""基础阶段必须独立于映射声明，拒绝混批及不匹配的生产输入。"""

import hashlib
from pathlib import Path
import sys
from tempfile import TemporaryDirectory
import unittest
from unittest.mock import patch

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import pack_base as base


class BasePackTests(unittest.TestCase):
    def setUp(self):
        self.version = "10.6.0-preview.1.unified.20000101.1"
        self.rows = {"Du." + name: {"dependencies": {}, "external": {}, "assets": []}
                     for name in base.PROJECTS}
        self.plan = {"projects": self.rows, "version": self.version, "tools": dict.fromkeys(base.TOOLS),
                     "archives": {}}
        self.web = self.rows["Du.Abp.Web.Common"]
        self.web["dependencies"]["Du.Abp"] = f"[{self.version}]"

    def test_no_adapter_or_mapping_lock(self):
        base.validate(self.plan)
        self.assertEqual(len(self.rows), 10)
        self.rows["Du.Abp.AutoMapper"] = {}
        with self.assertRaisesRegex(ValueError, "基础包集合"):
            base.validate(self.plan)

    def test_no_legacy_or_unversioned_edges(self):
        for version in ("10.6.0-preview.1", "[10.5.4]", "[10.5.1,)"):
            with self.subTest(version=version), self.assertRaisesRegex(ValueError, "内部边"):
                self.web["dependencies"]["Du.Abp"] = version
                base.validate(self.plan)

    def test_mapping_cannot_return_as_external_asset(self):
        for identity in ("AutoMapper/14.0.0", "Du.AutoMapper.Collection/11.0.1", "Abp/10.5.1"):
            self.web["assets"] = [identity]
            self.plan["archives"] = {identity: "unexpected"}
            with self.subTest(identity=identity), self.assertRaisesRegex(ValueError, "外部资产"):
                base.validate(self.plan)

    def test_reject_missing_or_changed_archive(self):
        with TemporaryDirectory() as folder:
            root = Path(folder).resolve()
            archives = {"Library/1.0.0": hashlib.sha256(b"original").hexdigest()}
            with self.assertRaisesRegex(ValueError, "缺包"):
                base.check_mirror(root, archives)
            file = root / "library.1.0.0.nupkg"
            file.write_bytes(b"changed")
            with self.assertRaisesRegex(ValueError, "漂移"):
                base.check_mirror(root, archives)
            file.write_bytes(b"original")
            base.check_mirror(root, archives)

    def test_export_uses_committed_bytes_only(self):
        with TemporaryDirectory() as folder:
            root = Path(folder).resolve()
            (root / "common.props").write_bytes(b"modified")
            record = b"100644 blob " + b"0" * 40 + b"\tcommon.props\0"
            with patch.object(base, "ROOT", root), patch.object(base.subprocess, "check_output", return_value=record):
                with self.assertRaisesRegex(ValueError, "构建输入漂移"):
                    base.export_source(root / "out", "a" * 40)
            self.assertFalse((root / "out").exists())

    def test_legacy_version_cannot_be_reused(self):
        self.plan["version"] = "10.6.0-preview.1"
        with self.assertRaisesRegex(ValueError, "基础包版本"):
            base.validate(self.plan)
