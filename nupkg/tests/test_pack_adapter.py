"""验证新线不能回落到旧适配器或其他引擎批次。"""

from pathlib import Path
import subprocess
import sys
import unittest
from xml.etree import ElementTree as ET

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import pack_adapter as adapter


class AdapterTests(unittest.TestCase):
    def setUp(self):
        version = "10.6.0-preview.1.unified.20000101.1"
        source = dict(commit="c", tree="t", branch="refs/heads/dev", version=version)
        self.plan = dict(**source, tools=dict.fromkeys(adapter.TOOLS + adapter.EXTRA_TOOLS), archives={})
        common = dict(publicRelease=False, tfm="net10.0", sdk="10.0.405")
        self.base = dict(source=dict(**source, **common, mode="local-base", inputs=dict.fromkeys(adapter.TOOLS)),
                         version=version, packages={"Du." + k: dict(version=version, dependencies={})
                                                    for k in adapter.PROJECTS})
        self.mapping = {
            adapter.ENGINE: dict(version="16.2.0-unified.20000101.2", dependencies={}),
            adapter.COLLECTION: dict(version="13.0.0-unified.20000101.1",
                                     dependencies={adapter.ENGINE: "[16.2.0-unified.20000101.2]"}),
        }
        self.engine = dict(source=dict(**common, mode="local-only"), packages=self.mapping)

    def validate(self):
        return adapter.validate(self.plan, self.base, self.engine)

    def test_single_adapter_project(self):
        src = adapter.ROOT / "src"
        owner = src / "Abp.AutoMapper" / "Abp.AutoMapper.csproj"
        self.assertEqual(ET.parse(owner).findtext(".//AssemblyName"), "Abp.AutoMapper")
        for project in src.rglob("*.csproj"):
            if {"bin", "obj"}.intersection(project.relative_to(src).parts):
                continue
            with self.subTest(project=project.relative_to(src)):
                xml = ET.parse(project)
                packages = {node.text for node in xml.iter("PackageId")}
                references = {node.get("Include") or node.get("Update") for node in xml.iter("PackageReference")}
                for name in packages | references:
                    if name and name.lower().startswith("du.abp.") and name.lower().endswith(".automapper"):
                        self.assertEqual(name, adapter.ADAPTER)
                if project == owner:
                    continue
                assemblies = {node.text.lower() for node in xml.iter("AssemblyName") if node.text}
                self.assertNotIn("abp.automapper", assemblies | {project.stem.lower()})
                self.assertNotIn(adapter.ADAPTER, packages)
                for node in xml.iter("Compile"):
                    path = node.get("Include", "").replace("\\", "/")
                    self.assertNotIn("abp.automapper/", path.lower())

    def test_extension_projects_only_import_shared_rules(self):
        for name in ("Abp.Extension", "Abp.Infrastructure", "Abp.SqlSugar", "Abp.Web.Extension"):
            with self.subTest(project=name):
                xml = ET.parse(adapter.ROOT / "src" / name / (name + ".csproj"))
                self.assertEqual([node.get("Project") for node in xml.iter("Import")],
                                 ["../../nupkg/unified-extensions.props"])

    def test_only_required_upstream_packages(self):
        self.assertEqual(set(self.validate()), {"Du.Abp", "Du.AutoMapper", "Du.AutoMapper.Collection"})
        del self.mapping[adapter.COLLECTION]
        with self.assertRaisesRegex(ValueError, "缺件"):
            self.validate()

    def test_reject_wrong_batch_or_generation(self):
        for value in ("14.0.1", "16.2.0-unified.19991231.1", "16.2.0"):
            with self.subTest(value=value), self.assertRaisesRegex(ValueError, "映射批次"):
                self.mapping[adapter.ENGINE]["version"] = value
                self.validate()

    def test_collection_must_pin_exact_engine(self):
        for edge in ("16.2.0-unified.20000101.2", "[16.2.0-unified.20000101.1]"):
            with self.subTest(edge=edge), self.assertRaisesRegex(ValueError, "引擎边"):
                self.mapping[adapter.COLLECTION]["dependencies"][adapter.ENGINE] = edge
                self.validate()

    def test_reject_competing_external_providers(self):
        for key in ("AutoMapper/16.2.0", "automapper.collection/13.0.0", "Du.Abp.Other.AutoMapper/1.0.0",
                    "du.abp.legacy.automapper/1.0.0"):
            with self.subTest(key=key), self.assertRaisesRegex(ValueError, "外部源"):
                self.plan["archives"] = {key: "unexpected"}
                self.validate()

    def test_reject_hidden_provider_in_base(self):
        self.base["packages"]["Du.Abp"]["dependencies"]["Abp.AutoMapper"] = "[10.5.4]"
        with self.assertRaisesRegex(ValueError, "非预期内部依赖"):
            self.validate()

    def test_reject_different_framework_build(self):
        self.base["packages"]["Du.Abp"]["version"] = "10.5.4"
        with self.assertRaisesRegex(ValueError, "框架版本"):
            self.validate()

    def use_mit_line(self):
        self.plan["mapperLine"] = "Mit14"
        self.engine["source"]["tfm"] = "net8.0"
        self.mapping[adapter.ENGINE] = dict(
            version="14.0.2", target="net8.0", dependencies={}, nupkg={"sha256": adapter.SIGNED_ENGINE},
            source=dict(mode="signed-nuget", publicRelease=True, tfm="net8.0", sdk="10.0.404"))
        self.mapping[adapter.COLLECTION] = dict(
            version="11.0.2-preview.local.20000101.2", target="net8.0", dependencies={adapter.ENGINE: "[14.0.2]"},
            source=self.engine["source"].copy())

    def test_mit_requires_explicit_line_and_signed_engine(self):
        self.use_mit_line()
        self.assertEqual(set(self.validate()), {"Du.Abp", adapter.ENGINE, adapter.COLLECTION})
        del self.plan["mapperLine"]
        with self.assertRaisesRegex(ValueError, "上游来源"):
            self.validate()
        self.plan["mapperLine"] = "Mit14"
        self.mapping[adapter.ENGINE]["nupkg"]["sha256"] = "0" * 64
        with self.assertRaisesRegex(ValueError, "签后"):
            self.validate()

    def test_mit_rejects_wrong_day_version_or_target(self):
        self.use_mit_line()
        for value in ("11.0.1", "11.0.2-preview.local.20000102.2", "11.0.2-preview.local.20000101.0",
                      "13.0.0-unified.20000101.1"):
            with self.subTest(value=value), self.assertRaisesRegex(ValueError, "集合须为"):
                self.mapping[adapter.COLLECTION]["version"] = value
                self.validate()
        self.use_mit_line()
        self.mapping[adapter.ENGINE]["source"]["sdk"] = "10.0.405"
        with self.assertRaisesRegex(ValueError, "映射来源"):
            self.validate()
        self.use_mit_line()
        self.mapping[adapter.COLLECTION]["target"] = "net10.0"
        with self.assertRaisesRegex(ValueError, "映射来源"):
            self.validate()

    def test_internal_upstreams_cannot_mix_preflight(self):
        self.use_mit_line()
        self.plan["purpose"] = adapter.pack.INTERNAL
        for source in (self.base["source"], self.engine["source"], self.mapping[adapter.COLLECTION]["source"]):
            with self.assertRaisesRegex(ValueError, "上游用途"):
                self.validate()
            source["purpose"] = adapter.pack.INTERNAL
        self.validate()
        self.assertNotIn("purpose", self.mapping[adapter.ENGINE]["source"])
        del self.plan["purpose"]
        with self.assertRaisesRegex(ValueError, "上游用途"):
            self.validate()

    def test_internal_extension_notice_is_consistent(self):
        folder = adapter.ROOT / "nupkg"
        notice = adapter.pack.INTERNAL_NOTICE
        self.assertIn(notice, (folder / "README.internal-production.md").read_text(encoding="utf-8"))
        for name in ("next-major-candidate.targets", "unified-extensions.props"):
            tree = ET.parse(folder / name)
            self.assertIn(notice, [item.text for item in tree.iter("PackageReleaseNotes")])
            self.assertTrue(any("DuUnifiedPurpose" in item.get("Condition", "")
                                for item in tree.iter("Error")))

    def test_adapter_package_gate_distinguishes_internal_and_preflight(self):
        # 单独调用制包前置目标，避免在回归测试中产生归档。
        project = adapter.ROOT / "src/Abp.AutoMapper/Abp.AutoMapper.csproj"
        internal = dict(PackageId=adapter.ADAPTER, DuUnified="true", DuUnifiedPack="true",
                        DuNextMajorPack="true", DuUnifiedMapperLine="Mit14",
                        DuUnifiedPurpose=adapter.pack.INTERNAL, DuNextMajorPreflight="false")
        for changes, accepted in [
            ({}, True),
            (dict(DuUnifiedPurpose="", DuNextMajorPreflight="true"), True),
            (dict(DuUnifiedPurpose="", DuNextMajorPreflight="true", DuUnifiedMapperLine=""), True),
            (dict(DuUnifiedPurpose=""), False),
            (dict(DuUnifiedPurpose="unknown"), False),
            (dict(DuNextMajorPreflight="true"), False),
            (dict(DuNextMajorPreflight=""), False),
            (dict(DuUnifiedMapperLine=""), False),
            (dict(DuUnified="false"), False),
            (dict(DuUnifiedPack="false"), False),
            (dict(DuNextMajorPack="false"), False),
        ]:
            with self.subTest(changes=changes):
                args = [f"-p:{k}={v}" for k, v in (internal | changes).items()]
                result = subprocess.run(["dotnet", "msbuild", project, "-nr:false", "-m:1",
                                         "-t:CheckAdapterPackage", *args], cwd=adapter.ROOT,
                                        stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True)
                self.assertEqual(result.returncode, 0 if accepted else 1, result.stdout)
                if not accepted:
                    self.assertIn("适配器", result.stdout)
