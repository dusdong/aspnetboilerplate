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

    def test_worktree_covers_added_modified_and_deleted_inputs(self):
        with TemporaryDirectory() as folder:
            root = Path(folder).resolve()
            (root / "common.props").write_bytes(b"edited")
            (root / "new.cs").write_bytes(b"new")
            tree = b"".join(b"100644 blob " + b"0" * 40 + b"\t" + name + b"\0"
                            for name in (b"common.props", b"deleted.cs"))
            listing = b"common.props\0deleted.cs\0new.cs\0"
            with patch.object(base, "ROOT", root), patch.object(base, "INPUTS", ("common.props",)), \
                    patch.object(base.subprocess, "check_output", side_effect=[tree, listing] * 4):
                plan = {"commit": "a" * 40, "worktree": base.worktree_inputs("a" * 40)}
                self.assertEqual(plan["worktree"]["changes"],
                                 {"common.props": "modified", "new.cs": "added", "deleted.cs": "deleted"})
                actual = base.verify_worktree(plan, root / "export")
                self.assertEqual(set(actual), {"common.props", "new.cs"})
                self.assertEqual((root / "export/new.cs").read_bytes(), b"new")
                self.assertFalse((root / "export/deleted.cs").exists())
                (root / "new.cs").write_bytes(b"unexpected")
                with self.assertRaisesRegex(ValueError, "工作树内容"):
                    base.verify_worktree(plan)
                (root / "new.cs").write_bytes(b"new")
                del plan["worktree"]["changes"]["deleted.cs"]
                with self.assertRaisesRegex(ValueError, "工作树内容"):
                    base.verify_worktree(plan)

    def test_worktree_rejects_remote_or_changed_source(self):
        producer = object.__new__(base.BasePack)
        producer.plan = {"worktree": {"files": {"src/Abp/A.cs": "a" * 64}}}
        row = {"source": "embedded", "name": "/_/src/Abp/A.cs", "algorithm": "sha256", "hash": "a" * 64}
        producer.verify_sources([row])
        for change in ({"source": "sourceLink"}, {"hash": "b" * 64}, {"name": "/_/src/Abp/B.cs"}):
            with self.subTest(change=change), self.assertRaisesRegex(ValueError, "嵌入源码"):
                producer.verify_sources([{**row, **change}])

    def test_legacy_version_cannot_be_reused(self):
        self.plan["version"] = "10.6.0-preview.1"
        with self.assertRaisesRegex(ValueError, "基础包版本"):
            base.validate(self.plan)

    def test_internal_purpose_needs_matching_plan_and_command(self):
        options = base.argparse.Namespace(purpose=None)
        base.check_purpose(options, self.plan)
        self.assertTrue(options.local_preflight)
        options.purpose = base.pack.INTERNAL
        with self.assertRaisesRegex(ValueError, "命令用途"):
            base.check_purpose(options, self.plan)
        self.plan["purpose"] = base.pack.INTERNAL
        with self.assertRaisesRegex(ValueError, "映射路线"):
            base.validate(self.plan)
        self.plan["mapperLine"] = "Mit14"
        with self.assertRaisesRegex(ValueError, "工作树"):
            base.validate(self.plan)
        self.plan["worktree"] = {}
        base.validate(self.plan)
        base.check_purpose(options, self.plan)
        self.assertFalse(options.local_preflight)
        options.purpose = None
        with self.assertRaisesRegex(ValueError, "命令用途"):
            base.check_purpose(options, self.plan)
        for bad in (None, "", "unknown"):
            self.plan["purpose"] = bad
            with self.subTest(purpose=bad), self.assertRaisesRegex(ValueError, "用途"):
                base.validate(self.plan)

    def test_internal_archive_rejects_old_metadata(self):
        metadata = base.ET.Element("metadata")
        notes = base.ET.SubElement(metadata, "releaseNotes")
        notes.text = base.pack.PREFLIGHT_MARKER
        base.pack.verify_notice(metadata, False, True)
        with self.assertRaisesRegex(ValueError, "用途"):
            base.pack.verify_notice(metadata, True, False)
        notes.text = base.pack.INTERNAL_NOTICE
        base.pack.verify_notice(metadata, True, False)
        with self.assertRaisesRegex(ValueError, "预验"):
            base.pack.verify_notice(metadata, False, True)
        for key, value in (("releaseNotes", notes.text), ("description", "仅限内部评估"),
                           ("icon", "abp_nupkg.png"), ("iconUrl", "legacy")):
            child = base.ET.SubElement(metadata, key)
            child.text = value
            with self.subTest(field=key), self.assertRaisesRegex(ValueError, "用途"):
                base.pack.verify_notice(metadata, True, False)
            metadata.remove(child)
