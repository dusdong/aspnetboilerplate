"""制取并逐包核对 10.6 的 .NET 10 框架候选。"""

import argparse
from hashlib import new as hash_bytes, sha256
import json
import os
from pathlib import Path
import shutil
import subprocess
import sys
from xml.etree import ElementTree as ET
from zipfile import ZipFile

from next_major_symbols import (CORE, MODULES, REPOSITORY, TFM, VERSION, document_rows, prepare_inspector)


ROOT = Path(__file__).resolve().parent.parent
SOURCE = "https://api.nuget.org/v3/index.json"
SDK = "10.0.405"
RUNTIME = "10.0.16"
PREFLIGHT_MARKER = "本地制包预验。该归档仅用于验证工作树中的制包工具，不得发行。"
INTERNAL = "internal-production"
INTERNAL_NOTICE = "公司内部生产候选，供同一主体自有系统内部构建、部署、备份与恢复。当前流程不授权外发或跨主体交付。第三方和开源许可下的已有权利不变。符号按源码管理。"
TOOL_INPUTS = ("nupkg/pack-next-major.py", "nupkg/next-major-candidate.targets",
               "nupkg/README.next-major-package.md", "nupkg/inspect-next-major.cs", "nupkg/next_major_symbols.py")
PREFLIGHT_PATHS = {*TOOL_INPUTS, "nupkg/README.next-major.md", "doc/next-major-build.md"}
PROPERTIES = ("PackageId", "PackageVersion", "AssemblyName", "RootNamespace", "TargetFramework", "TargetFrameworks",
              "TargetPath", "ProjectAssetsFile", "RepositoryCommit", "RepositoryUrl",
              "GeneratePackageOnBuild", "IncludeSymbols", "SymbolPackageFormat", "Version")


def require(condition, message):
    if not condition:
        raise ValueError(message)


def verify_notice(metadata, internal, preflight):
    notes = metadata.findall("{*}releaseNotes")
    if internal:
        require(not preflight and len(notes) == 1 and notes[0].text == INTERNAL_NOTICE and
                metadata.find("{*}icon") is None and metadata.find("{*}iconUrl") is None and
                not any(marker in "".join(metadata.itertext()) for marker in
                        ("本地验证候选", "预验", "仅限内部评估", "禁止分发", "不得发行")), "内部用途声明不符")
    else:
        require(not any(item.text == INTERNAL_NOTICE for item in notes) and
                (metadata.findtext("{*}releaseNotes") == PREFLIGHT_MARKER) == preflight,
                "本地预验标记与制包模式不符")


def digest(path):
    return sha256(path.read_bytes()).hexdigest()


def read(path):
    return json.loads(path.read_bytes())


def write(path, data):
    path.write_text(json.dumps(data, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")


def git(*args):
    return subprocess.check_output(["git", "-C", ROOT, *args], text=True).strip()


def framework_id(name):
    return name.split(".", 1)[0].lower() in {"abp", "automapper"} or name.lower().startswith(("du.abp", "du.automapper"))


def archive_member(package, names, suffix):
    paths = [name for name in names if name.endswith(suffix)]
    require(len(paths) == 1, f"{package.filename}: 应有唯一 {suffix} 文件，实际为 {paths}")
    return paths[0]


def package_entries(package):
    entries = [entry.filename for entry in package.infolist() if not entry.is_dir()]
    require(len(set(entries)) == len(entries), f"{package.filename}: 存在重复成员")
    return entries


def nuspec(package, entries):
    root = ET.fromstring(package.read(archive_member(package, entries, ".nuspec")))
    require(root.find("{*}metadata") is not None, f"{package.filename}: 缺少 nuspec metadata")
    return root.find("{*}metadata")


class Pack:
    version = VERSION
    projects = ROOT
    public_source = SOURCE
    sqlite_version = "10.0.15"
    extra_properties = ()

    def __init__(self, options):
        self.options = options
        self.output = options.output.resolve()
        self.feed = self.output / "feed"
        self.symbols = self.output / "symbols"
        self.root = self.output / options.scope
        self.root.mkdir(parents=True)
        self.mapping = read(options.mapping)
        self.packages = self.mapping["candidatePackages"]
        require(self.mapping["plannedVersion"] == self.version and self.mapping["sources"]["nuget.org"] == SOURCE,
                "候选映射的版本或 NuGet 源不符")
        require(set(self.packages) == {f"Du.{name}" for name in (*CORE, *MODULES)}, "候选映射必须覆盖指定的十一包")
        require(digest(options.core_baseline) == self.mapping["coreBaselineSha256"],
                "五核心签后契约基线的摘要与映射不符")
        self.versions = {name: self.version for name in self.packages}
        self.reuse = self.mapping["independentReuse"]
        require({name: row["version"] for name, row in self.reuse.items()} ==
                {"Du.AutoMapper": "14.0.1", "Du.AutoMapper.Collection": "11.0.1"}, "独立映射包版本与锁定输入不符")
        self.versions.update({name: item["version"] for name, item in self.reuse.items()})
        self.cache = self.root / "packages"
        self.env = {
            **os.environ, "NUGET_PACKAGES": str(self.cache), "NUGET_HTTP_CACHE_PATH": str(self.root / "http-cache"),
            "NUGET_PLUGINS_CACHE_PATH": str(self.root / "plugins-cache"), "NUGET_SCRATCH": str(self.root / "nuget-scratch"),
            "DOTNET_CLI_HOME": str(self.root / "dotnet-home"), "TMPDIR": str(self.root / "tmp"),
            "DOTNET_CLI_UI_LANGUAGE": "en", "DOTNET_NOLOGO": "1", "DOTNET_CLI_TELEMETRY_OPTOUT": "1",
            "MSBUILDDISABLENODEREUSE": "1", "DOTNET_SKIP_FIRST_TIME_EXPERIENCE": "1",
        }
        (self.root / "tmp").mkdir()
        (self.root / "logs").mkdir()
        (self.root / "staging").mkdir()
        cfg = ET.Element("configuration")
        sources = ET.SubElement(cfg, "packageSources")
        mapping = ET.SubElement(cfg, "packageSourceMapping")
        for node in (sources, mapping, ET.SubElement(cfg, "fallbackPackageFolders")):
            ET.SubElement(node, "clear")
        for key, value, patterns in (("next-major-local", self.feed, sorted(self.packages)), ("nuget.org", self.public_source, ("*",))):
            ET.SubElement(sources, "add", key=key, value=str(value))
            mapped = ET.SubElement(mapping, "packageSource", key=key)
            for pattern in patterns:
                ET.SubElement(mapped, "package", pattern=pattern)
        ET.indent(cfg)
        self.config = self.root / "NuGet.Config"
        ET.ElementTree(cfg).write(self.config, encoding="utf-8", xml_declaration=True)

    def run(self, label, *args, cwd=ROOT, public_error=None):
        command = [self.options.dotnet, *map(str, args)]
        log = self.root / "logs" / f"{label}.log"
        result = subprocess.run(command, cwd=cwd, env=self.env, capture_output=True)
        log.write_bytes(result.stdout)
        log.with_suffix(".stderr").write_bytes(result.stderr)
        with (self.root / "commands.jsonl").open("a", encoding="utf-8") as stream:
            stream.write(json.dumps({"command": command, "cwd": str(cwd), "exit": result.returncode,
                                     "stdout": str(log)}, ensure_ascii=False) + "\n")
        require(result.returncode == 0, public_error or
                f"{label} 退出 {result.returncode}，查看 {log} 与 {log.with_suffix('.stderr')}")
        return result.stdout

    def source_proof(self):
        self.commit = git("rev-parse", "HEAD")
        require(self.commit == self.options.commit, "须从指定完整框架提交制包")
        status = git("status", "--porcelain", "--untracked-files=all")
        if self.options.local_preflight:
            paths = set(git("diff", "--no-renames", "--name-only", "HEAD").splitlines())
            untracked = git("ls-files", "--others", "--exclude-standard").splitlines()
            require(paths <= PREFLIGHT_PATHS and not untracked,
                    "本地预验只允许登记的制包工具及说明存在工作树差异")
            require(git("diff", "--cached", "--name-only") == "", "本地预验要求暂存为空")
        else:
            require(not status, "须在指定完整提交的干净框架检出中运行")
        remote = git("remote", "get-url", "origin").removesuffix(".git")
        require(remote == REPOSITORY.removesuffix(".git"), "框架检出的 origin 应登记维护 fork")
        branch = self.options.branch
        require(branch.startswith("refs/heads/"), "须用完整 refs/heads/ 分支登记源码")
        require(git("rev-parse", branch) == self.commit, "登记分支未指向该候选提交")
        sdk = self.run("sdk", "--version").decode().strip()
        require(sdk == SDK, f"制包 SDK 应为 {SDK}，实际为 {sdk}")
        self.proof = {
            "commit": self.commit, "tree": git("rev-parse", "HEAD^{tree}"), "repository": REPOSITORY,
            "branch": branch, "version": self.version, "tfm": TFM, "mappingSha256": digest(self.options.mapping),
            "sdk": sdk,
            "coreBaselineSha256": digest(self.options.core_baseline),
            "mode": "local-preflight" if self.options.local_preflight else "production",
            "toolCommit": None if self.options.local_preflight else self.commit,
            "inputs": {path: digest(ROOT / path) for path in
                       (*TOOL_INPUTS, "global.json", "LICENSE.md", "nupkg/abp_nupkg.png")},
        }
        shutil.copyfile(self.options.mapping, self.root / "candidate-mapping.json")
        shutil.copyfile(self.options.core_baseline, self.root / "core-baseline.json")
        write(self.root / "source.json", self.proof)

    def evaluate(self, name, project, label, properties):
        raw = self.run(f"{name}-{label}", "msbuild", project, "-nologo", *properties,
                       f"-getProperty:{','.join(PROPERTIES)}", "-getItem:PackageReference,ProjectReference")
        return json.loads(raw)

    def verify_assets(self, assets, expected, products):
        graph = read(assets)
        require(set(graph["targets"]) == {TFM} and [Path(folder) for folder in graph["packageFolders"]] == [self.cache],
                f"{assets}: 还原目标或缓存不符")
        direct = graph["project"]["frameworks"][TFM].get("dependencies", {})
        direct_framework = {name: item["version"] for name, item in direct.items() if framework_id(name)}
        require(direct_framework == {name: f"[{self.versions[name]}, {self.versions[name]}]" for name in expected},
                f"{assets}: 还原直接边不符 {direct_framework}")
        require(set(graph["project"]["restore"]["sources"]) == {str(self.feed), self.public_source},
                f"{assets}: 包源与显式映射不符")
        all_expected = set(expected)
        pending = list(expected)
        while pending:
            parent = pending.pop()
            locked = self.packages[parent] if parent in self.packages else self.reuse[parent]
            for child in locked["dependencies"].keys() - all_expected:
                all_expected.add(child)
                pending.append(child)
        consumed = {}
        for identity, selected in graph["targets"][TFM].items():
            name, version = identity.split("/", 1)
            if not framework_id(name):
                continue
            require(name in self.versions and version == self.versions[name], f"{assets}: 出现非本批框架或映射包 {identity}")
            directory = self.cache / graph["libraries"][identity]["path"]
            archive = directory / f"{name.lower()}.{version}.nupkg"
            hash_value = digest(archive)
            cache_metadata = read(directory / ".nupkg.metadata")
            if name in self.packages:
                selected_path = self.packages[name]["sourceProject"].split("/")[-1].removesuffix(".csproj") + ".dll"
                expected_asset = f"lib/{TFM}/{selected_path}"
                expected_hash = products[name]["nupkg"]["sha256"]
                expected_source = str(self.feed)
            else:
                locked = self.reuse[name]
                name_in_dll = name.removeprefix("Du.") + ".dll"
                expected_asset = f"lib/{locked['assetFramework']}/{name_in_dll}"
                expected_hash = locked["archiveSha256"]
                expected_source = self.public_source if self.public_source != SOURCE else locked["source"]
            require(hash_value == expected_hash and cache_metadata["source"].rstrip("/") == expected_source.rstrip("/")
                    and set(selected["compile"]) == {expected_asset} and set(selected["runtime"]) == {expected_asset},
                    f"{identity}: 还原包摘要、来源或资产归属不符")
            consumed[name] = {"version": version, "source": expected_source, "asset": expected_asset, "sha256": hash_value}
        require(set(consumed) == all_expected, f"{assets}: 解析闭包不符 {sorted(consumed)}")
        return consumed

    def verify_archives(self, name, ordinary, candidate, stage, expected, baseline):
        package_id = f"Du.{name}"
        nupkg = stage / f"{package_id}.{self.version}.nupkg"
        snupkg = stage / f"{package_id}.{self.version}.snupkg"
        dll_member = f"lib/{TFM}/{name}.dll"
        pdb_member = f"lib/{TFM}/{name}.pdb"
        with ZipFile(nupkg) as package, ZipFile(snupkg) as symbols:
            main_entries, symbol_entries = package_entries(package), package_entries(symbols)
            lib_assets = {item for item in main_entries if item.startswith("lib/")}
            expected_assets = {dll_member, f"lib/{TFM}/{name}.xml"}
            if name == "Abp":
                expected_assets.add(f"lib/{TFM}/{name}.runtimeconfig.json")
            require(lib_assets == expected_assets, f"{package_id}: 主包 lib 资产不符 {sorted(lib_assets)}")
            require({item for item in symbol_entries if item.startswith("lib/")} == {pdb_member},
                    f"{package_id}: 符号包 lib 资产不符")
            require(not any(item.startswith(("ref/", "runtimes/")) for item in main_entries + symbol_entries),
                    f"{package_id}: 意外的独立编译或 RID 资产")
            dependencies = None
            for archive, names in ((package, main_entries), (symbols, symbol_entries)):
                metadata = nuspec(archive, names)
                repository = metadata.find("{*}repository")
                require(metadata.findtext("{*}id") == package_id and metadata.findtext("{*}version") == self.version
                        and repository is not None and repository.attrib == {
                            "type": "git", "url": REPOSITORY, "branch": self.options.branch, "commit": self.commit,
                        }, f"{archive.filename}: 包 ID、版本或仓库元数据不符")
                internal = getattr(self.options, "purpose", None) == INTERNAL
                verify_notice(metadata, internal, self.options.local_preflight)
                groups = metadata.findall("{*}dependencies/{*}group")
                require(len(groups) == 1 and groups[0].get("targetFramework") == TFM,
                        f"{archive.filename}: 依赖目标不符")
                deps = {item.attrib["id"]: item.attrib["version"] for item in groups[0]}
                require(len(deps) == len(groups[0]) and {k: v for k, v in deps.items() if framework_id(k)} == expected,
                        f"{archive.filename}: 框架与映射依赖边不符 {deps}")
                if name == "Abp.AspNetCore":
                    require(deps.get("Microsoft.AspNetCore.Mvc.NewtonsoftJson") == "10.0.16",
                            f"{archive.filename}: NewtonsoftJson 下限应为 10.0.16")
                if dependencies is None:
                    dependencies = deps
                require(dependencies == deps, f"{archive.filename}: 符号包依赖与主包不符")
            metadata = nuspec(package, main_entries)
            license_file = metadata.find("{*}license")
            require(license_file is not None and license_file.attrib == {"type": "file"} and license_file.text == "LICENSE.md"
                    and metadata.findtext("{*}readme") == "README.md", f"{package_id}: 许可或说明元数据不符")
            documents = {"LICENSE.md": "LICENSE.md", "README.md": "nupkg/README.next-major-package.md"}
            if internal:
                require(INTERNAL_NOTICE in package.read("README.md").decode() and
                        "abp_nupkg.png" not in main_entries + symbol_entries, f"{package_id}: 内部说明或图标不符")
            else:
                require(metadata.findtext("{*}icon") == "abp_nupkg.png", f"{package_id}: 图标元数据不符")
                documents["abp_nupkg.png"] = "nupkg/abp_nupkg.png"
            for member, source in documents.items():
                require(package.read(member) == (self.projects / source).read_bytes(), f"{package_id}: {member} 的字节不符")
            dll = stage / f"{name}.dll"
            pdb = stage / f"{name}.pdb"
            dll.write_bytes(package.read(dll_member))
            pdb.write_bytes(symbols.read(pdb_member))
            built = Path(candidate["TargetPath"])
            require(digest(built) == digest(dll) and digest(built.with_suffix(".pdb")) == digest(pdb),
                    f"{package_id}: 归档 DLL 或 PDB 与 Release 输出不符")
            inspection = json.loads(self.run(f"{name}-inspect", "run", "--project", self.tool, "--no-build",
                                             "-c", "Release", "--", dll, pdb,
                                             public_error=f"{package_id}: {dll_member} / {pdb_member} 结构无效"))
            require(inspection["assembly"]["name"] == name and inspection["target"] == ".NETCoreApp,Version=v10.0"
                    and ordinary["RootNamespace"] == candidate["RootNamespace"],
                    f"{package_id}: 程序集、根命名空间或 TargetFrameworkAttribute 不符")
            if baseline:
                require(inspection["assembly"] == baseline["assembly"] and
                        inspection["manifestResources"] == baseline["manifestResources"],
                        f"{package_id}: 程序集身份或清单资源与签后 .NET 10 基线不符")
            issues, rows = document_rows(inspection, self.commit)
            self.verify_sources(rows)
            inspection["issues"] = issues
            inspection["sourceVerification"] = rows
            write(stage / "inspect.json", inspection)
            failures = issues + [f"{row['name'] or row['row']} {row['reason']}" for row in rows
                                 if row["status"] == "mismatch"]
            require(not failures, f"{package_id}: {dll_member} / {pdb_member} " + "; ".join(failures))
        return {
            "nupkg": {"name": nupkg.name, "sha256": digest(nupkg), "members": main_entries},
            "snupkg": {"name": snupkg.name, "sha256": digest(snupkg), "members": symbol_entries},
            "dependencies": dependencies, "dll": {"path": dll_member, "sha256": digest(dll)},
            "pdb": {"path": pdb_member, "sha256": digest(pdb)}, "inspection": inspection,
        }

    def verify_sources(self, rows):
        for row in rows:
            if row["status"] != "pending":
                continue
            relative = row["name"].removeprefix("/_/")
            # 核对固定 Git 对象，忽略文件或当前检出内容均不能替代提交。
            source = subprocess.run(["git", "-C", ROOT, "cat-file", "blob", f"{self.commit}:{relative}"],
                                    stdout=subprocess.PIPE, stderr=subprocess.DEVNULL)
            if source.returncode or hash_bytes(row["algorithm"], source.stdout).hexdigest() != row["hash"]:
                row.update(status="mismatch", reason="source.gitBlob")
            else:
                row.update(status="verified", verifiedBy="gitBlob")

    def prepare_tool(self):
        self.tool = prepare_inspector(self.root / "tool")
        self.run("inspect-restore", "restore", self.tool, "--configfile", self.config, "--disable-build-servers")
        self.run("inspect-build", "build", self.tool, "--no-restore", "--disable-build-servers", "-c", "Release")

    def pack(self, name, products, baseline):
        pack_id = f"Du.{name}"
        plan = self.packages[pack_id]
        expected = plan["dependencies"]
        project = self.projects / f"src/{name}/{name}.csproj"
        require(project.relative_to(self.projects).as_posix() == plan["sourceProject"] and plan["target"] == TFM
                and plan["version"] == self.version and plan["source"] == "next-major-local",
                f"{pack_id}: 映射中的项目、目标、版本或来源不符")
        common = ("-p:Configuration=Release", "-p:UseSharedCompilation=false", f"-p:ArtifactsPath={self.root / 'artifacts'}")
        pack = (*common, *self.extra_properties, "-p:DuNextMajorPack=true", f"-p:DuNextMajorVersion={self.version}",
                f"-p:DuNextMajorPreflight={str(self.options.local_preflight).lower()}",
                f"-p:RepositoryCommit={self.commit}",
                f"-p:RepositoryBranch={self.options.branch}", f"-p:DuNextMajorDotnet={self.options.dotnet}",
                f"-p:DuNextMajorInspector={self.tool.parent / 'bin' / 'Release' / TFM / 'inspect-next-major.dll'}",
                f"-p:CustomAfterMicrosoftCommonTargets={self.projects / 'nupkg/next-major-candidate.targets'}")
        normal = self.evaluate(name, project, "normal-evaluation", common)["Properties"]
        evaluation = self.evaluate(name, project, "pack-evaluation", pack)
        candidate = evaluation["Properties"]
        require(normal["PackageId"] == normal["AssemblyName"] == name and normal["TargetFramework"] == TFM
                and not normal["TargetFrameworks"],
                f"{name}: 普通源码身份或目标不符 {normal}")
        require(candidate["PackageId"] == pack_id and candidate["PackageVersion"] == self.version
                and candidate["AssemblyName"] == name and candidate["TargetFramework"] == TFM
                and candidate["GeneratePackageOnBuild"] == "false" and candidate["SymbolPackageFormat"] == "snupkg"
                and not candidate["TargetFrameworks"] and not evaluation["Items"]["ProjectReference"],
                f"{pack_id}: 显式制包求值不符 {candidate}")
        references = [item for item in evaluation["Items"]["PackageReference"] if framework_id(item["Identity"])]
        require(len(references) == len(expected) and {item["Identity"]: item["Version"] for item in references} == expected,
                f"{pack_id}: 显式制包的直接边不符 {references}")
        stage = self.root / "staging" / name
        stage.mkdir()
        self.run(f"{name}-restore", "restore", project, *pack, "--configfile", self.config, "--disable-build-servers")
        assets = Path(candidate["ProjectAssetsFile"])
        consumed = self.verify_assets(assets, expected, products)
        shutil.copyfile(assets, stage / "project.assets.json")
        self.run(f"{name}-build", "build", project, *pack, "--no-restore", "--disable-build-servers")
        self.run(f"{name}-pack", "pack", project, *pack, "--no-restore", "--no-build", "--disable-build-servers",
                 "--output", stage)
        result = self.verify_archives(name, normal, candidate, stage, expected, baseline)
        result["consumed"] = consumed
        result["assetsSha256"] = digest(stage / "project.assets.json")
        shutil.move(stage / result["nupkg"]["name"], self.feed)
        shutil.move(stage / result["snupkg"]["name"], self.symbols)
        print(f"{pack_id} {self.version} 验收通过", flush=True)
        return result

    def mapping_probe(self, products):
        consumer_repo = self.options.consumer_repo.resolve()
        template = "2e9536872673a7ff1986a19e798c51684d16afe5"
        project_root = self.root / "consumer"
        template_dir = project_root / "template"
        template_dir.mkdir(parents=True)
        files = ("AutoMapperProbe.csproj", "ProbeModule.cs", "Program.cs", "Projection.cs", "projection-columns.json")
        inputs = {}
        for name in files:
            source = consumer_repo / "validation" / "automapper" / name
            destination = Path(shutil.copyfile(source, project_root / name))
            inputs[name] = digest(destination)
        for folder, names in (
            ("AbpCompanyName.AbpProjectName.Application/Users/Dto", ("UserMapProfile", "UserDto", "CreateUserDto")),
            ("AbpCompanyName.AbpProjectName.Core/Authorization/Users", ("User",)),
            ("AbpCompanyName.AbpProjectName.Core/Authorization/Roles", ("Role",)),
        ):
            for name in names:
                relative = f"aspnet-core/src/{folder}/{name}.cs"
                original = subprocess.check_output(["git", "-C", consumer_repo / "module-zero-core-template",
                                                    "show", f"{template}:{relative}"])
                destination = template_dir / f"{name}.cs"
                destination.write_bytes(original)
                inputs[relative] = digest(destination)
        write(self.root / "probe-inputs.json", {"consumerFiles": inputs, "templateCommit": template,
              "sqlite": self.sqlite_version, "runtime": RUNTIME})
        project = project_root / "AutoMapperProbe.csproj"
        properties = (f"-p:TargetFramework={TFM}", "-p:Configuration=Release", "-p:AdapterPackage=Du.Abp.AutoMapper",
                      f"-p:AdapterVersion={self.version}", "-p:ZeroPackage=Du.Abp.ZeroCore", f"-p:ZeroVersion={self.version}",
                      f"-p:SqliteVersion={self.sqlite_version}", "-p:UseSharedCompilation=false")
        self.run("mapping-restore", "restore", project, *properties, "--configfile", self.config, "--disable-build-servers")
        expected = {name: f"[{self.version}]" for name in ("Du.Abp.AutoMapper", "Du.Abp.ZeroCore")}
        consumed = self.verify_assets(project_root / "obj/project.assets.json", expected, products)
        write(self.root / "consumed.json", consumed)
        self.run("mapping-build", "build", project, *properties, "--no-restore", "--disable-build-servers")
        output = project_root / "bin" / "Release" / TFM
        report_path = self.root / "business.json"
        self.run("mapping-run", "exec", "--fx-version", RUNTIME, output / "AutoMapperProbe.dll", report_path,
                 project_root / "projection-columns.json")
        report = read(report_path)
        require(report["configuration"]["bootstrapped"] and
                report["configuration"]["mapper"] == "Abp.AutoMapper.AutoMapperObjectMapper" and
                report["scenarios"] == dict.fromkeys(("user", "collection", "projection"), "passed"),
                "固定模板的映射配置、对象更新、集合更新或 SQLite 查询投影未通过")
        for name in ("Du.Abp.AutoMapper", "Du.Abp.Zero.Common", "Du.AutoMapper", "Du.AutoMapper.Collection"):
            item = consumed[name]
            dll = Path(item["asset"]).name
            loaded = [row for row in report["assemblies"] if row["Name"] == dll.removesuffix(".dll")]
            version = item["version"]
            archive_path = self.cache / name.lower() / version / f"{name.lower()}.{version}.nupkg"
            with ZipFile(archive_path) as archive:
                expected_hash = sha256(archive.read(item["asset"])).hexdigest()
            require(len(loaded) == 1 and Path(loaded[0]["Path"]) == output / dll
                    and loaded[0]["Sha256"] == expected_hash, f"{dll}: 映射进程实载与已验包成员不符")
        print("映射配置、在位对象与集合更新、SQLite 查询投影及实载验收通过", flush=True)

    def produce(self):
        self.source_proof()
        baseline = read(self.options.core_baseline)
        products = {}
        if self.options.scope == "core":
            self.feed.mkdir()
            self.symbols.mkdir()
            projects = CORE
        else:
            previous_stage = "core" if self.options.scope == "modules" else "modules"
            previous = read(self.output / previous_stage / "manifest.json")
            require(previous["source"] == self.proof, "核心包与本次配套模块的源码、SDK 或映射输入不符")
            products.update(previous["packages"])
            expected = CORE if previous_stage == "core" else (*CORE, *MODULES)
            require(set(products) == {f"Du.{name}" for name in expected}, "前序清单的包范围不符")
            for package in products.values():
                for field, folder in (("nupkg", self.feed), ("snupkg", self.symbols)):
                    artifact = folder / package[field]["name"]
                    require(digest(artifact) == package[field]["sha256"], f"核心输入摘要不符：{artifact}")
            projects = MODULES
        if self.options.scope == "mapping":
            self.mapping_probe(products)
            return
        self.prepare_tool()
        for name in projects:
            package_id = f"Du.{name}"
            products[package_id] = self.pack(name, products, baseline[package_id] if name in CORE else None)
        write(self.root / "manifest.json", {"source": self.proof, "packages": products})
        manifest = self.output / ("core-nupkg.sha256" if self.options.scope == "core" else "nupkg.sha256")
        manifest.write_text("".join(f"{item['sha256']}  {item['name']}\n"
                                    for item in (entry["nupkg"] for entry in products.values())), encoding="ascii")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("scope", choices=("core", "modules", "mapping"))
    parser.add_argument("--commit", required=True)
    parser.add_argument("--branch", required=True)
    parser.add_argument("--mapping", type=Path, required=True)
    parser.add_argument("--core-baseline", type=Path, required=True, help="固定同目标签后核心契约基线")
    modes = parser.add_mutually_exclusive_group()
    modes.add_argument("--servicing-input", type=Path, help="本地补丁输入清单，只允许独立输出")
    parser.add_argument("--input-sha256", help="外部核准的本地补丁输入摘要")
    parser.add_argument("--previous-sha256", help="本地补丁前一阶段的清单摘要")
    modes.add_argument("--local-preflight", action="store_true", help="使用工作树制包工具生成仅供本地验证的归档")
    parser.add_argument("--output", type=Path, required=True)
    parser.add_argument("--dotnet", default="dotnet")
    parser.add_argument("--consumer-repo", type=Path, help="含固定模板 Git 对象及映射探针的协调仓")
    options = parser.parse_args()
    if options.scope == "mapping" and options.consumer_repo is None:
        parser.error("mapping 需要 --consumer-repo")
    try:
        if options.servicing_input:
            from next_major_servicing import local_pack
            packer = local_pack(Pack, options)
        else:
            require(not options.input_sha256 and not options.previous_sha256, "仅补丁模式可指定输入摘要")
            options.mapping = options.mapping.resolve()
            options.core_baseline = options.core_baseline.resolve()
            packer = Pack(options)
        try:
            packer.produce()
        except Exception:
            (packer.root / "exit-code.txt").write_text("1\n")
            raise
        (packer.root / "exit-code.txt").write_text("0\n")
    except (ValueError, OSError, KeyError, subprocess.CalledProcessError) as error:
        print(error, file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
