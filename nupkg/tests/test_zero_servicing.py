"""补丁批次只接受本角色和指定来源的真实归档。"""

import json
from pathlib import Path
import sys
from tempfile import TemporaryDirectory
import unittest
from zipfile import ZipFile

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import zero_servicing as local


class ServicingTests(unittest.TestCase):
    def setUp(self):
        self.root = Path(self.enterContext(TemporaryDirectory())).resolve()

    def test_digest_and_path(self):
        folder = self.root / "safe"
        folder.mkdir()
        path = folder / "item"
        path.write_bytes(b"frozen")
        row = {"path": "item", "sha256": local.checksum(b"frozen")}
        self.assertEqual(local.archive(folder, row), path)
        path.write_bytes(b"other")
        with self.assertRaisesRegex(ValueError, "摘要"):
            local.archive(folder, row)
        outside = self.root / "outside"
        outside.write_bytes(b"frozen")
        for relative in ("../outside", "link"):
            if relative == "link":
                (folder / "link").symlink_to(outside)
            with self.subTest(path=relative), self.assertRaisesRegex(ValueError, "越界"):
                local.archive(folder, row | {"path": relative})

    def test_reject_managed_package_in_external_source(self):
        file = self.root / "Other.nupkg"
        with ZipFile(file, "w") as z:
            z.writestr("x.nuspec", "<package><metadata><id>Du.Abp</id><version>1.0.0</version></metadata></package>")
        with self.assertRaisesRegex(ValueError, "第三方源"):
            local.verify_mirror(self.root, {file.name: local.checksum(file.read_bytes())})
        with self.assertRaisesRegex(ValueError, "多件"):
            local.verify_mirror(self.root, {})

    def test_require_exact_transitive_edges(self):
        records = {"Du.Abp": {"version": "1.0.0", "dependencies": {}},
                   "Du.Feature": {"version": "2.0.0", "dependencies": {"Du.Abp": "[1.0.0]"}}}
        self.assertEqual(local.closure(["Du.Feature"], records), set(records))
        for version in ("[1.0.1]", "1.0.0", "[1.0.0,)"):
            records["Du.Feature"]["dependencies"]["Du.Abp"] = version
            with self.subTest(version=version), self.assertRaisesRegex(ValueError, "错批"):
                local.closure(["Du.Feature"], records)

    def test_role_source_and_cache(self):
        folder = self.root / "du.abp/1.0.0"
        folder.mkdir(parents=True)
        file = folder / "du.abp.1.0.0.nupkg"
        file.write_bytes(b"approved")
        row = {"version": "1.0.0", "sha256": local.checksum(file.read_bytes()), "source": "framework"}
        meta = folder / ".nupkg.metadata"
        meta.write_text(json.dumps({"source": "framework"}))
        graph = self.root / "graph"
        graph.write_text(json.dumps({"targets": {"net10.0": {}}, "packageFolders": {str(self.root): {}},
                                     "libraries": {"Du.Abp/1.0.0": {"type": "package", "path": "du.abp/1.0.0"}}}))
        local.verify_graph(graph, self.root, {"Du.Abp": row}, self.root, {})
        with self.assertRaisesRegex(ValueError, "第三方"):
            local.verify_graph(graph, self.root, {}, self.root, {})
        meta.write_text(json.dumps({"source": "support"}))
        with self.assertRaisesRegex(ValueError, "来源"):
            local.verify_graph(graph, self.root, {"Du.Abp": row}, self.root, {})

    def test_replacement_requires_one_expected_edge(self):
        project = self.root / "X.csproj"
        edge = '<PackageReference Include="Du.Abp" Version="[10.5.4]" />'
        for content in ("", edge + edge, edge.replace("10.5.4", "10.5.1")):
            project.write_text(content)
            with self.assertRaisesRegex(ValueError, "唯一"):
                local.update_edge(project, "Abp", "10.5.4", "new")
            self.assertEqual(project.read_text(), content)
