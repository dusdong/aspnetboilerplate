"""测试组件使用独立批次，只消费指定的 Du.Abp。"""

from pathlib import Path
import sys
import unittest

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import pack_test_support as support


class SupportTests(unittest.TestCase):
    def setUp(self):
        version = "10.6.0-preview.1.unified.20000101.1"
        source = dict(mode="local-base", publicRelease=False, tfm="net10.0", sdk="10.0.405",
                      repository=support.pack.REPOSITORY, branch="refs/heads/dev", version=version,
                      inputs=dict.fromkeys(support.TOOLS))
        self.base = dict(source=source, version=version, packages={
            "Du." + name: dict(version=version) for name in support.PROJECTS})
        self.rows = {
            "Du." + name: dict(dependencies={"Du.Abp": f"[{version}]"}, external=external, assets=[],
                               rootNamespace="Abp", assembly=dict(name=name, version="10.5.1.0",
                                                                 culture="neutral", publicKeyToken=None))
            for name, external in (("Abp.HangFire", {"Hangfire.Core": "1.8.24"}), ("Abp.TestBase", {}))
        }
        self.plan = dict(version="0.2.0-preview.unified.20000102.9", branch="refs/heads/dev",
                         tools=dict.fromkeys(support.TOOL_PATHS), projects=self.rows, archives={})

    def test_separate_candidate_and_host_modules(self):
        support.validate(self.plan, self.base)
        self.rows["Du.Abp.HangFire.AspNetCore"] = self.rows.pop("Du.Abp.HangFire")
        with self.assertRaisesRegex(ValueError, "集合"):
            support.validate(self.plan, self.base)

    def test_strict_core_edges(self):
        for name, row in self.rows.items():
            for bad in ("[10.5.4]", "[10.6.0,)", self.base["version"]):
                with self.subTest(name=name, bad=bad), self.assertRaisesRegex(ValueError, "精确依赖不符 " + name.removeprefix("Du.")):
                    row["dependencies"]["Du.Abp"] = bad
                    support.validate(self.plan, self.base)
            row["dependencies"]["Du.Abp"] = f"[{self.base['version']}]"

    def test_wrong_hangfire_dependency(self):
        self.rows["Du.Abp.HangFire"]["external"] = {"Hangfire.AspNetCore": "1.8.24"}
        with self.assertRaisesRegex(ValueError, "精确依赖"):
            support.validate(self.plan, self.base)

    def test_reject_original_in_external_mirror(self):
        self.rows["Du.Abp.TestBase"]["assets"] = ["Abp/10.5.0"]
        self.plan["archives"] = {"Abp/10.5.0": "invalid"}
        with self.assertRaisesRegex(ValueError, "外部解析"):
            support.validate(self.plan, self.base)

    def test_require_original_assembly(self):
        self.rows["Du.Abp.TestBase"]["assembly"]["name"] = "Du.Abp.TestBase"
        with self.assertRaisesRegex(ValueError, "程序集"):
            support.validate(self.plan, self.base)

    def test_wrong_base_version(self):
        self.base["packages"]["Du.Abp"]["version"] = "10.5.4"
        with self.assertRaisesRegex(ValueError, "基础批次"):
            support.validate(self.plan, self.base)
