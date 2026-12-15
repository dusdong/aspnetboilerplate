"""验证新线不能回落到旧适配器或其他引擎批次。"""

from pathlib import Path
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
