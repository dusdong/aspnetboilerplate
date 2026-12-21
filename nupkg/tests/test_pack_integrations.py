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

    def select_mit(self):
        self.plan.update(mapperLine="Mit14", worktree={"files": {}, "changes": {}})
        self.plan["tools"][integrations.MIT_TARGETS] = "digest"
        self.base["source"].update(inputMode="worktree", commitRole="baseline",
                                   repository=integrations.pack.REPOSITORY)

    def test_mit_requires_matching_worktree_and_tool(self):
        self.select_mit()
        integrations.validate(self.plan, self.base)
        for field in ("mapperLine", "worktree"):
            value = self.plan.pop(field)
            with self.subTest(field=field), self.assertRaisesRegex(ValueError, "路线"):
                integrations.validate(self.plan, self.base)
            self.plan[field] = value
        del self.plan["tools"][integrations.MIT_TARGETS]
        with self.assertRaisesRegex(ValueError, "工具"):
            integrations.validate(self.plan, self.base)

    def test_mit_rejects_historical_source_and_unknown_line(self):
        self.select_mit()
        del self.base["source"]["commitRole"]
        with self.assertRaisesRegex(ValueError, "基础来源"):
            integrations.validate(self.plan, self.base)
        self.plan["mapperLine"] = "Other"
        with self.assertRaisesRegex(ValueError, "路线"):
            integrations.validate(self.plan, self.base)

    def test_observability_inputs_are_isolated(self):
        observability = integrations.exporter_for(integrations.OBSERVABILITY)
        integration = integrations.exporter_for(integrations.INTEGRATIONS)
        self.assertIn("nupkg/TERMS.txt", observability.INPUTS)
        self.assertNotIn("LICENSE.md", observability.INPUTS)
        self.assertIn("LICENSE.md", integration.INPUTS)
        self.assertNotIn("nupkg/TERMS.txt", integration.INPUTS)

    def test_internal_terms_are_only_selected_for_observability(self):
        chosen = integrations.pack.INTERNAL
        for group in (integrations.OBSERVABILITY, integrations.INTEGRATIONS):
            inputs = integrations.exporter_for(group, chosen).INPUTS
            self.assertNotIn("nupkg/TERMS.txt", inputs)
            self.assertEqual(integrations.INTERNAL_TERMS in inputs, group == integrations.OBSERVABILITY)
            self.assertEqual("LICENSE.md" in inputs, group == integrations.INTEGRATIONS)
        terms = (integrations.ROOT / integrations.INTERNAL_TERMS).read_text(encoding="utf-8")
        self.assertIn(integrations.pack.INTERNAL_NOTICE, terms)
        self.assertNotIn("评估", terms)

    def test_internal_base_must_match_purpose_and_day(self):
        self.select_mit()
        self.plan["purpose"] = integrations.pack.INTERNAL
        with self.assertRaisesRegex(ValueError, "上游用途"):
            integrations.validate(self.plan, self.base)
        self.base["source"]["purpose"] = integrations.pack.INTERNAL
        integrations.validate(self.plan, self.base)
        self.plan["version"] = "0.2.0-preview.unified.20000102.1"
        with self.assertRaisesRegex(ValueError, "日期"):
            integrations.validate(self.plan, self.base)
