"""集成和观测必须共用已验的基础批次，保留两类模块的独立身份。"""

from pathlib import Path
import sys
import unittest

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import pack_integrations as integrations


class IntegrationTests(unittest.TestCase):
    def setUp(self):
        version = "10.6.0-preview.1.unified.20000101.1"
        source = dict(commit="c", tree="t", branch="refs/heads/dev")
        self.base = dict(source=dict(**source, version=version, inputs=dict.fromkeys(integrations.TOOLS),
                                    mode="local-base", publicRelease=False, tfm="net10.0", sdk="10.0.405"),
                         version=version, packages={"Du." + name: dict(version=version, dependencies={})
                                                   for name in integrations.PROJECTS})
        self.rows = {"Du." + name: dict(dependencies={"Du.Abp": f"[{version}]"}, assets=[], external={})
                     for name in integrations.INTEGRATIONS + integrations.OBSERVABILITY}
        self.plan = dict(**source, tools=dict.fromkeys(integrations.TOOLS + integrations.EXTRA_TOOLS),
                         version="0.2.0-preview.unified.20000101.1", projects=self.rows, archives={})

    def test_closed_set(self):
        integrations.validate(self.plan, self.base)
        self.assertEqual(len(self.rows), 10)
        del self.rows["Du.Abp.Serilog"]
        with self.assertRaisesRegex(ValueError, "集合"):
            integrations.validate(self.plan, self.base)

    def test_original_and_mapping_not_external(self):
        for name in ("Abp", "abp.Zero.Common", "AutoMapper", "Du.AutoMapper.Collection"):
            key = name + "/1.0.0"
            self.rows["Du.Abp.MailKit"]["assets"] = [key]
            self.plan["archives"] = {key: "invalid"}
            with self.subTest(name=name), self.assertRaisesRegex(ValueError, "外部解析"):
                integrations.validate(self.plan, self.base)

    def test_require_precise_internal_versions(self):
        for version in ("[10.5.4]", "[10.6.0,)", self.base["version"], "[" + self.plan["version"] + "]"):
            self.rows["Du.Abp.OpenTelemetry"]["dependencies"]["Du.Abp"] = version
            with self.subTest(version=version), self.assertRaisesRegex(ValueError, "内部边"):
                integrations.validate(self.plan, self.base)

    def test_reject_changed_base_tool(self):
        self.plan["tools"]["nupkg/pack_base.py"] = "changed"
        with self.assertRaisesRegex(ValueError, "上游工具"):
            integrations.validate(self.plan, self.base)

    def test_reject_base_mismatch(self):
        self.base["source"]["tree"] = "other"
        with self.assertRaisesRegex(ValueError, "基础批次"):
            integrations.validate(self.plan, self.base)

    def test_no_cycles(self):
        self.rows["Du.Abp.ZeroCore.OpenIddict"]["dependencies"]["Du.Abp.AspNetCore.OpenIddict"] = (
            "[" + self.plan["version"] + "]")
        with self.assertRaisesRegex(ValueError, "顺序"):
            integrations.validate(self.plan, self.base)
