"""候选符号的路径、源码对账与缺件续核回归。"""

import importlib.util
import json
import os
from hashlib import sha256
from pathlib import Path
import subprocess
import sys
from tempfile import TemporaryDirectory
from types import SimpleNamespace
import unittest
from unittest.mock import MagicMock, patch
from urllib.error import URLError
from xml.sax.saxutils import escape

NUPKG = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(NUPKG))
from next_major_symbols import RAW_REPOSITORY, document_rows, prepare_inspector, resolve_source

SPEC = importlib.util.spec_from_file_location("verify_symbols", NUPKG / "verify-next-major-symbols.py")
verify_symbols = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(verify_symbols)
COMMIT = "a" * 40
RAW = RAW_REPOSITORY + COMMIT + "/"


class PortablePdbCases(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        scratch = TemporaryDirectory(prefix="next-major-symbol-tests-")
        cls.addClassCleanup(scratch.cleanup)
        cls.root = Path(scratch.name).resolve()
        cls.config = cls.root / "NuGet.Config"
        cls.config.write_text("<configuration><packageSources><clear/></packageSources></configuration>", encoding="utf-8")
        cls.env = {**os.environ, "DOTNET_CLI_HOME": str(cls.root / "home"),
                   "NUGET_PACKAGES": str(cls.root / "packages"), "DOTNET_NOLOGO": "1",
                   "DOTNET_CLI_TELEMETRY_OPTOUT": "1", "MSBUILDDISABLENODEREUSE": "1"}
        cls.dotnet = os.environ.get("DOTNET", "dotnet")
        project = prepare_inspector(cls.root / "tool")
        cls.build(project)
        cls.inspector = project.parent / "bin/Release/net10.0/inspect-next-major.dll"

    @classmethod
    def build(cls, project):
        result = subprocess.run([cls.dotnet, "build", project, "--configfile", cls.config,
                                 "-c", "Release", "--disable-build-servers"], env=cls.env,
                                cwd=NUPKG, capture_output=True, text=True)
        if result.returncode:
            raise RuntimeError(result.stdout.replace(str(cls.root), "<测试目录>") + result.stderr)

    def fixture(self, name, *, map_source=True, safe_dll=True, value=1, unmapped=False,
                generated=False, embed_generated=True, sha1=False, private_key=None):
        root = self.root / name
        tracked = root / "tracked"
        source = tracked / "src/Source.cs"
        source.parent.mkdir(parents=True)
        source.write_text(
            '[assembly: System.Runtime.Versioning.TargetFramework(".NETCoreApp,Version=v10.0")]\n'
            f"public static class Source {{ public static int Get() => {value}; }}", encoding="utf-8",
        )
        source_link = root / "source-link.json"
        mapping = {private_key or "/_/*": RAW + "*"}
        if unmapped:
            mapping = {"/_/src/Absent/*": RAW + "src/Absent/*"}
        source_link.write_text(json.dumps({"documents": mapping}), encoding="utf-8")
        path_map = [f"{tracked}/=/_/"] if map_source else []
        extra_items = ""
        if generated:
            generated_file = root / "generated/Fixture.g.cs"
            generated_file.parent.mkdir()
            generated_file.write_text("//" + "测试" * 3000 +
                                      "\npublic static class Fixture { public static int Get() => 5; }",
                                      encoding="utf-8")
            path_map.append(f"{generated_file.parent}/=/_generated/Abp/")
            extra_items = f'<Compile Include="{escape(str(generated_file))}"/>'
            if embed_generated:
                extra_items += f'<EmbeddedFiles Include="{escape(str(generated_file))}"/>'
            ordinary = source.parent / "Embedded.cs"
            ordinary.write_text("public static class Embedded { public static int Get() => 6; }", encoding="utf-8")
            extra_items += f'<Compile Include="{escape(str(ordinary))}"/><EmbeddedFiles Include="{escape(str(ordinary))}"/>'
        project = root / "Abp.csproj"
        features = "<Features>pdb-path-determinism</Features>" if safe_dll else ""
        algorithm = "<ChecksumAlgorithm>SHA1</ChecksumAlgorithm>" if sha1 else ""
        project.write_text(f"""<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework><DebugType>portable</DebugType>
    <EnableDefaultCompileItems>false</EnableDefaultCompileItems>
    <GenerateAssemblyInfo>false</GenerateAssemblyInfo>
    <GenerateTargetFrameworkAttribute>false</GenerateTargetFrameworkAttribute>
    <EnableSourceControlManagerQueries>false</EnableSourceControlManagerQueries>
    <EmbedUntrackedSources>false</EmbedUntrackedSources><EnableSourceLink>false</EnableSourceLink>
    <SourceLink>{escape(str(source_link))}</SourceLink>
    <PathMap>{escape(",".join(path_map))}</PathMap>{features}{algorithm}
  </PropertyGroup>
  <ItemGroup><Compile Include="{escape(str(source))}"/>{extra_items}</ItemGroup>
</Project>""", encoding="utf-8")
        self.build(project)
        dll = root / "obj/Release/net10.0/Abp.dll"
        return dll, dll.with_suffix(".pdb")

    def inspection(self, dll, pdb):
        result = subprocess.check_output([self.dotnet, self.inspector, dll, pdb], env=self.env)
        self.assertNotIn(str(self.root).encode(), result)
        return json.loads(result)

    def test_only_codeview_has_private_path_and_normalization_is_limited(self):
        dll, pdb = self.fixture("codeview", safe_dll=False)
        initial = self.inspection(dll, pdb)
        self.assertEqual(initial["issues"], ["dll.codeView.path"])
        self.assertIsNone(initial["pdb"]["Path"])
        before, source_before = dll.read_bytes(), pdb.read_bytes()
        physical = str(pdb).encode() + b"\0"
        self.assertEqual(before.count(physical), 1)
        subprocess.run([self.dotnet, self.inspector, "--normalize-fody-codeview", dll, pdb],
                       env=self.env, check=True)
        after = self.inspection(dll, pdb)
        self.assertEqual(after["issues"], [])
        self.assertEqual(after["pdb"]["Path"], "Abp.pdb")
        self.assertEqual(after["pdb"]["Guid"], initial["pdb"]["Guid"])
        self.assertEqual(after["pdb"]["Stamp"], initial["pdb"]["Stamp"])
        self.assertEqual(pdb.read_bytes(), source_before)
        self.assertEqual(dll.read_bytes(), before.replace(physical, b"Abp.pdb".ljust(len(physical), b"\0"), 1))

    def test_only_pdb_has_private_document_path(self):
        dll, pdb = self.fixture("private-doc", map_source=False)
        inspection = self.inspection(dll, pdb)
        self.assertEqual(inspection["pdb"]["Path"], "Abp.pdb")
        self.assertEqual(inspection["issues"], ["pdb.documents[1].name"])
        self.assertIsNone(inspection["documents"][0]["name"])

    def test_same_named_pdb_from_another_batch_is_rejected(self):
        dll, _ = self.fixture("batch-a")
        _, other = self.fixture("batch-b", value=2)
        inspection = self.inspection(dll, other)
        self.assertEqual(inspection["issues"], ["dll.codeView.pdbId", "dll.pdbChecksum"])
        saved = dll.read_bytes()
        rejected = subprocess.run([self.dotnet, self.inspector, "--normalize-fody-codeview", dll, other],
                                  env=self.env, capture_output=True)
        self.assertEqual(rejected.returncode, 1)
        self.assertNotIn(str(self.root).encode(), rejected.stderr)
        self.assertEqual(dll.read_bytes(), saved)

    def test_unmapped_document_remains_failed(self):
        dll, pdb = self.fixture("unmapped", unmapped=True)
        issues, rows = document_rows(self.inspection(dll, pdb), COMMIT)
        self.assertEqual(issues, [])
        self.assertEqual([(row["status"], row["reason"]) for row in rows], [("mismatch", "pdb.sourceLink.unmapped")])

    def test_source_link_rejects_windows_drive_and_unc_keys(self):
        for name, key in (("drive", r"X:\private\*"), ("unc", r"\\server\share\*")):
            with self.subTest(name=name):
                dll, pdb = self.fixture(name, private_key=key)
                inspection = self.inspection(dll, pdb)
                self.assertEqual(inspection["issues"], ["pdb.sourceLink.key[1]"])
                self.assertEqual(inspection["sourceLink"]["documents"], {})
                self.assertNotIn(key, json.dumps(inspection))

    def test_known_source_and_both_embedded_document_kinds(self):
        dll, pdb = self.fixture("embedded", generated=True, sha1=True)
        issues, rows = document_rows(self.inspection(dll, pdb), COMMIT)
        self.assertEqual(issues, [])
        by_kind = {row["source"]: row for row in rows}
        self.assertEqual(len(by_kind), 3)
        self.assertEqual(by_kind["sourceLink"]["url"], RAW + "src/Source.cs")
        self.assertEqual(by_kind["sourceLink"]["status"], "pending")
        self.assertEqual(by_kind["generated"]["status"], "verified")
        self.assertEqual(by_kind["embedded"]["status"], "verified")
        self.assertTrue(all(row["algorithm"] == "sha1" for row in rows))

    def test_nonembedded_generated_document_is_rejected(self):
        dll, pdb = self.fixture("missing-generated", generated=True, embed_generated=False)
        issues, rows = document_rows(self.inspection(dll, pdb), COMMIT)
        generated = next(row for row in rows if row["source"] == "generated")
        self.assertIn(f"pdb.documents[{generated['row']}].generated", issues)
        self.assertEqual(generated["status"], "mismatch")


class DownloadCases(unittest.TestCase):
    def test_wrong_commit_and_other_file_url_are_rejected(self):
        document = {"name": "/_/src/Source.cs"}
        wrong_commit = RAW_REPOSITORY + "b" * 40 + "/*"
        for mapping, reason in (({"/_/*": wrong_commit}, "pdb.sourceLink.commit"),
                                ({document["name"]: RAW + "src/Other.cs"}, "pdb.sourceLink.path")):
            self.assertEqual(resolve_source(document, mapping, COMMIT), (None, reason))

    def test_digest_mismatch_is_not_checkpointed(self):
        with TemporaryDirectory() as temp:
            identity = (RAW + "src/Source.cs", "sha256", sha256(b"abc").hexdigest())
            with patch.object(verify_symbols, "fetch_url", return_value=b"other"):
                result = verify_symbols.verify_download(identity, Path(temp), 1)
            self.assertEqual(result, {"status": "mismatch", "reason": "http.digest"})
            self.assertEqual(list(Path(temp).iterdir()), [])

    def test_short_http_response_is_pending_even_if_its_bytes_match(self):
        url = RAW + "src/Source.cs"
        data = b"partial"
        response = MagicMock()
        response.status = 200
        response.geturl.return_value = url
        response.headers = {"Content-Length": str(len(data) + 1)}
        response.read.return_value = data
        with TemporaryDirectory() as temp, patch.object(verify_symbols, "build_opener") as opener:
            opener.return_value.open.return_value.__enter__.return_value = response
            result = verify_symbols.verify_download((url, "sha256", sha256(data).hexdigest()), Path(temp), 1)
            self.assertEqual(result, {"status": "pending", "reason": "http.interrupted"})
            self.assertEqual(list(Path(temp).iterdir()), [])

    def test_interrupted_download_retries_only_missing_unique_url(self):
        with TemporaryDirectory() as temp:
            options = SimpleNamespace(work=Path(temp), jobs=2, timeout=1)
            first, second = RAW + "src/First.cs", RAW + "src/Second.cs"
            status = {"status": "pending", "algorithm": "sha256", "source": "sourceLink"}
            row_a = dict(status, url=first, hash=sha256(b"first").hexdigest())
            row_b = dict(status, url=second, hash=sha256(b"second").hexdigest())
            report = {"schema": 1, "commit": COMMIT, "packages": {
                "Du.Abp": {"documents": [row_a.copy(), row_b.copy()]},
                "Du.Abp.Web.Common": {"documents": [row_a.copy()]},
            }}

            def incomplete(url, _):
                if url == second:
                    raise URLError("fixture disconnect")
                return b"first"

            with patch.object(verify_symbols, "fetch_url", side_effect=incomplete) as fetch:
                verify_symbols.download_sources(report, options)
            self.assertCountEqual([call.args[0] for call in fetch.call_args_list], [first, second])
            verify_symbols.count_report(report)
            self.assertEqual(report["counts"]["verified"], 2)
            self.assertEqual(report["counts"]["pending"], 1)
            for name, rows in (("Du.Abp", [row_a.copy(), row_b.copy()]), ("Du.Abp.Web.Common", [row_a.copy()])):
                report["packages"][name]["documents"] = rows
            with patch.object(verify_symbols, "fetch_url", return_value=b"second") as fetch:
                verify_symbols.download_sources(report, options)
            fetch.assert_called_once_with(second, 1)
            verify_symbols.count_report(report)
            self.assertEqual(report["counts"]["documents"], 3)
            self.assertEqual(report["counts"]["verified"], 3)
            self.assertEqual(report["counts"]["pending"], 0)
            self.assertEqual(report["packages"]["Du.Abp"]["documents"][0]["verifiedBy"], "httpsCache")


if __name__ == "__main__":
    unittest.main(verbosity=2)
