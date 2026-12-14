"""从经核准的经典、私有扩展和框架包输入制备独立本地支持包。"""

import difflib
import json
import os
from pathlib import Path
import re
import shutil
import subprocess
from xml.etree import ElementTree as ET
from zipfile import ZipFile

import next_major_servicing as base
from next_major_servicing import checksum, exact, require


TOOLS = ("pack-zero-trial.py", "pack-zero-integrations.py", "pack-zero-extensions.py",
         "pack-observability.py", "build-observability.py", "verify-observability.py",
         "LoadedModules.cs", "zero_servicing.py")
TESTS = {"Abp.AutoMapper.Compatibility.Tests": "Du.Abp.Plastic.AutoMapper",
         "Abp.Extension.Hangfire.Tests": "Du.Abp.Extension"}
ROOT = Path(__file__).resolve().parent


def checked(path, digest):
    data = exact(path)
    require(checksum(data) == digest, f"摘要不符 {path}")
    return data


def read(path):
    return json.loads(exact(path))


def archive(directory, row):
    path = directory / row["path"]
    require(path.resolve().is_relative_to(directory), f"包路径越界 {path}")
    checked(path, row["sha256"])
    return path


def identity(path):
    with ZipFile(path) as package:
        spec, = [p for p in package.namelist() if p.endswith(".nuspec")]
        meta = ET.fromstring(package.read(spec)).find("{*}metadata")
        return meta.findtext("{*}id"), meta.findtext("{*}version")


def verify_framework(path, digest):
    lock = json.loads(checked(path, digest))
    names = {"Du." + name for name in (*base.CORE, *base.MODULES)}
    require(lock["mode"] == "local-servicing" and lock["publicRelease"] is False
            and lock["source"]["commit"] == base.COMMIT and lock["source"]["tree"] == base.TREE
            and re.fullmatch(r"10\.6\.0-preview\.1\.servicing\.[0-9]{8}\.[1-9][0-9]*", lock["version"])
            and names == set(lock["packages"]) and set(lock["reuse"]) == {"Du.AutoMapper", "Du.AutoMapper.Collection"},
            "框架模式、源码、版本或全集不符")
    for name, row in (lock["packages"] | lock["reuse"]).items():
        version = row["version"]
        if name in names:
            require(version == lock["version"], f"框架混批 {name}")
            symbols = archive(path.parent, row["symbols"])
            require(identity(symbols) == (name, version), f"符号身份不符 {name}")
        package = archive(path.parent, row)
        require(identity(package) == (name, version), f"框架身份不符 {name}")
    return lock


def verify_mirror(directory, hashes):
    require(directory.resolve() == directory and directory.is_dir(), "离线源路径不符")
    require({p.name for p in directory.iterdir()} == set(hashes), "离线源多件或缺件")
    for file, digest in hashes.items():
        path = directory / file
        checked(path, digest)
        name, _ = identity(path)
        require(file.endswith(".nupkg") and name.lower() != "abp" and not name.lower().startswith(("du.", "abp.")),
                f"第三方源不得含受管包 {file}")


def private_export(repo, destination, plan, historical):
    def git(*args):
        return subprocess.check_output(["git", "--no-replace-objects", "-C", repo, *args])

    current = plan["base"]
    require(git("rev-parse", "HEAD").decode().strip() == current
            and git("rev-parse", "HEAD^{tree}").decode().strip() == plan["tree"]
            and not git("diff", "--cached", "--name-only"), "私有输入提交、树或暂存不符")
    paths = ("Abp.Extension", "Directory.Build.props", "eng/PackageVersions.props",
             "eng/TestPackageVersions.props", "tests/Directory.Build.props", *("tests/" + n for n in TESTS))
    require(set(plan["changes"]) == {"eng/PackageVersions.props", "eng/TestPackageVersions.props"},
            "私有叠加清单不符")
    original = {}
    for entry in git("ls-tree", "-rz", current, "--", *paths).split(b"\0")[:-1]:
        header, name = entry.decode().split("\t", 1)
        mode, kind, oid = header.split()
        require(kind == "blob" and mode in ("100644", "100755"), f"私有输入类型不符 {name}")
        blob = git("cat-file", "blob", oid)
        original[name] = checksum(blob)
        if name in plan["changes"]:
            item = plan["changes"][name]
            require(original[name] == item["before"] and oid == item["blob"], f"私有基线不符 {name}")
            blob = checked(repo / name, item["after"])
        else:
            checked(repo / name, original[name])
        target = destination / name
        target.parent.mkdir(exist_ok=True, parents=True)
        target.write_bytes(blob)
    # 当前工程已删除旧候选导入。只在导出副本恢复该导入，不替换当前源码。
    project = destination / "Abp.Extension/Abp.Extension.csproj"
    legacy = plan["historical"]
    old = git("show", legacy + ":Abp.Extension/Abp.Extension.csproj")
    line = b'  <Import Project="../eng/FrameworkExtensionCandidate.props" Condition="\'$(FrameworkExtensionLine)\' != \'\'" />\n'
    require(old.count(line) == 1 and old.replace(line, b"") == exact(project), "私有扩展除导入外存在差异")
    props = "eng/FrameworkExtensionCandidate.props"
    content = git("show", legacy + ":" + props)
    require(checksum(content) == historical["legacy"][props]["before"], "历史导入规则不符")
    (destination / props).write_bytes(content)
    return original, old


def update_edge(path, name, old, new):
    data = exact(path)
    edge = f'<PackageReference Include="Du.{name}" Version="[{old}]"'.encode()
    require(data.count(edge) == 1, f"预期唯一精确依赖 {path} {name}")
    path.write_bytes(data.replace(edge, edge.replace(old.encode(), new.encode())))


def prepare(run, tools):
    work, lock = run.work, run.lock
    inventory = json.loads(checked(Path(run.spec["classic"]), lock["source"]["inventorySha256"]))
    exported = base.snapshot(work / "baseline", inventory, lock["source"]["inputs"])
    require(checksum(json.dumps(exported, sort_keys=True).encode()) == lock["source"]["exportSha256"],
            "经典导出与十一包输入不同")
    classic = work / "classic"
    paths = ("common.props", "configureawait.props", "LICENSE.md", "Directory.Build.props",
             "global.json", "nupkg/abp_nupkg.png", "nupkg/plastic-framework-extension.props",
             "nupkg/TERMS.txt", "nupkg/Observability.targets", "test/Observability.Tests/",
             "test/FrameworkExtensions.PackageConsumer/", "test/Zero.Settings.PackageConsumer/",
             "src/Abp.AutoMapper/", *("src/" + n + "/" for n in tools.MODULES if n != "Abp.Extension"))
    for path, digest in exported.items():
        if path in paths or any(path.startswith(p) for p in paths if p.endswith("/")):
            target = classic / path
            target.parent.mkdir(parents=True, exist_ok=True)
            target.write_bytes(checked(work / "baseline" / path, digest))
    shutil.copyfile(classic / "global.json", work / "global.json")
    private = work / "private"
    original, old = private_export(run.args.abpcore, private, run.private, run.historical)
    before = {"classic/" + k: v for k, v in tools.hashes(classic).items()}
    before.update({"private/" + k: v for k, v in tools.hashes(private).items()})
    projects = {k: (work / k).read_bytes() for k in before if k.endswith((".props", ".csproj"))}
    edges = {}
    framework = lock["version"]
    for name in tools.MODULES:
        project = classic / "src" / name / (name + ".csproj")
        if name in tools.integ.MODULES:
            versions = dict.fromkeys(tools.BASE, framework) | dict.fromkeys(tools.integ.MODULES, run.version)
            edges[name] = tools.integ.prepare(project, versions)
        else:
            if name == "Abp.Extension":
                (private / "Abp.Extension/Abp.Extension.csproj").write_bytes(old)
                project = private / "eng/FrameworkExtensionCandidate.props"
            direct = (tools.ext.PACKAGES | {"Abp.Serilog": ["Abp.AspNetCore"], "Abp.OpenTelemetry": ["Abp"]})[name]
            edges[name] = {}
            for dep in direct:
                if dep in tools.BASE:
                    update_edge(project, dep, "10.5.1" if dep == "Abp.EntityFrameworkCore" else "10.5.4", framework)
                edges[name]["Du." + dep] = "[" + (framework if dep in tools.BASE else run.version) + "]"
    for name, package in TESTS.items():
        path = private / "tests" / name / (name + ".csproj")
        xml = ET.parse(path)
        ref, = xml.iter("ProjectReference")
        ref.tag, ref.attrib = "PackageReference", {"Include": package, "Version": "[" + run.version + "]"}
        for target in xml.iter("TargetFrameworks"):
            target.tag, target.text = "TargetFramework", "net10.0"
        xml.write(path, encoding="utf-8")
    after = {k: checksum(exact(work / k)) for k in before}
    changes = [k for k in before if before[k] != after[k]]
    require(len(changes) == len(tools.MODULES) + 1 + len(TESTS), "项目变更范围不符")
    (work / "inputs.diff").write_text("".join(line for k in changes for line in difflib.unified_diff(
        projects[k].decode().splitlines(True), (work / k).read_text().splitlines(True), k, k)))
    run.inputs = dict(base=base.COMMIT, privateInput=run.private["base"], historicalRules=tools.ext.LEGACY,
                      frameworkSha256=run.spec["frameworkSha256"], version=run.version, line="Du",
                      inputSha256=run.args.input_sha256, tools=run.spec["tools"], privateOriginal=original,
                      before=before, sha256=after, edges=edges)
    tools.obs.write(work / "inputs.json", run.inputs)
    return edges


def closure(roots, records):
    pending, reached = list(roots), set()
    while pending:
        name = pending.pop()
        if name in reached:
            continue
        reached.add(name)
        for key, requested in records[name]["dependencies"].items():
            if key.startswith("Du."):
                require(key in records and requested == f"[{records[key]['version']}]", f"{name} 依赖错批 {key}")
                pending.append(key)
    return reached


def verify_graph(assets, cache, allowed, mirror, hashes):
    graph = read(assets)
    require(set(graph["targets"]) == {"net10.0"} and set(graph["packageFolders"]) == {str(cache)},
            f"目标或包缓存不符 {assets}")
    rows = {}
    seen = set()
    for key, entry in graph["libraries"].items():
        if entry["type"] == "project":
            continue
        name, version = key.split("/")
        folder = cache / entry["path"]
        require(folder.resolve().is_relative_to(cache), f"包缓存越界 {key}")
        file = f"{name}.{version}.nupkg".lower()
        source = read(folder / ".nupkg.metadata")["source"]
        if name in allowed:
            row = allowed[name]
            require(version == row["version"] and source == row["source"], f"{key} 来源或版本不符")
            seen.add(name)
            digest = row["sha256"]
        else:
            require(not name.lower().startswith(("du.", "abp.")) and name.lower() != "abp" and
                    source == str(mirror) and file in hashes, f"{key} 非核准第三方包")
            digest = hashes[file]
        checked(folder / file, digest)
        rows[key] = dict(sha256=digest, source=source)
    require(seen == allowed.keys(), f"{assets} 实际受管包与角色不符 {seen ^ allowed.keys()}")
    require(not any(log["code"] in ("NU1603", "NU1605", "NU1608") or log["level"] == "Error"
                    for log in graph.get("logs", [])), f"{assets} 存在近似还原、降级或依赖冲突")
    return rows


class Batch:
    def __init__(self, args, tools):
        self.args, self.tools = args, tools
        self.version, self.work = args.version, args.artifacts
        self.spec = spec = json.loads(checked(args.servicing_input, args.input_sha256))
        require(spec["version"] == self.version and re.fullmatch(r"0\.2\.0-preview\.svc\.[0-9]{8}\.[1-9][0-9]*",
                self.version), "补丁编号不符")
        require(self.work.resolve() == self.work and not self.work.is_relative_to(base.ROOT)
                and not self.work.is_relative_to(args.abpcore) and not self.work.is_relative_to(args.source),
                "输出须使用独立绝对路径")
        self.framework = Path(spec["framework"])
        self.lock = verify_framework(self.framework, spec["frameworkSha256"])
        self.private = json.loads(checked(Path(spec["private"]), spec["privateSha256"]))
        self.historical = json.loads(checked(Path(spec["historical"]), self.private["historicalProof"]))
        require(self.historical["commit"] == self.private["historical"] == tools.ext.LEGACY,
                "历史规则提交不符")
        self.preflight()
        verify_mirror(args.source, spec["mirrorHashes"])
        self.work.mkdir(mode=0o700)
        self.feed = self.work / "du"
        self.feed.mkdir()
        self.items = {}
        self.roles = {}
        self.edges = prepare(self, tools)
        sdk = self.command(self.work, "sdk", "--version").strip()
        require(sdk == "10.0.405", f"SDK 不符 {sdk}")

    def preflight(self):
        require(base.git("rev-parse", "HEAD").decode().strip() == base.COMMIT
                and base.git("symbolic-ref", "HEAD").decode().strip() == base.REF
                and base.git("remote", "get-url", "origin").decode().strip().removesuffix(".git")
                == base.REPOSITORY.removesuffix(".git") and not base.git("diff", "--cached", "--name-only"),
                "经典基线、分支、来源或暂存不符")
        require(set(self.spec["tools"]) == set(TOOLS), "工具清单不符")
        for name, digest in self.spec["tools"].items():
            checked(ROOT / name, digest)

    def command(self, stage, label, *args):
        cmd = ["dotnet", *map(str, args)]
        env = os.environ | {"NUGET_PACKAGES": str(stage / "cache"), "NUGET_HTTP_CACHE_PATH": str(stage / "http"),
                            "DOTNET_PROCESSOR_COUNT": "2", "MSBUILDDISABLENODEREUSE": "1",
                            "DOTNET_CLI_USE_MSBUILD_SERVER": "0"}
        result = subprocess.run(cmd, cwd=stage, env=env, stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
        log = stage / (label + ".log")
        log.write_bytes(result.stdout)
        with (self.work / "commands.jsonl").open("a") as stream:
            stream.write(json.dumps(dict(cwd=str(stage), command=cmd, log=str(log), exit=result.returncode)) + "\n")
        require(result.returncode == 0, f"命令失败 {log}")
        return result.stdout.decode()

    def configure(self, role, roots):
        stage = self.work / "stages" / role
        stage.mkdir(parents=True)
        allowed = {}
        framework = self.lock["packages"]
        records = dict(framework)
        for name, item in self.items.items():
            records["Du." + name] = item | {"version": self.version, "path": "du/" + item["file"]}
        expected = closure(roots, records)
        require(expected.intersection(framework) <= set(self.lock["roles"]["trial-integrations"]),
                f"{role} 超出制备允许框架子集")
        cfg = ET.Element("configuration")
        sources = ET.SubElement(cfg, "packageSources")
        mapping = ET.SubElement(cfg, "packageSourceMapping")
        for elem in (sources, mapping, ET.SubElement(cfg, "fallbackPackageFolders")):
            ET.SubElement(elem, "clear")
        for source, folder, names in (("framework", self.framework.parent, expected.intersection(framework)),
                                      ("support", self.work, expected.difference(framework))):
            if not names:
                continue
            dest = stage / source
            dest.mkdir()
            ET.SubElement(sources, "add", key=source, value=str(dest))
            group = ET.SubElement(mapping, "packageSource", key=source)
            for name in sorted(names):
                row = records[name]
                file = archive(folder, row)
                target = dest / f"{name}.{row['version']}.nupkg"
                shutil.copyfile(file, target)
                checked(target, row["sha256"])
                ET.SubElement(group, "package", pattern=name)
                allowed[name] = dict(version=row["version"], sha256=row["sha256"], source=str(dest))
        ET.SubElement(sources, "add", key="third", value=str(self.args.source))
        ET.SubElement(ET.SubElement(mapping, "packageSource", key="third"), "package", pattern="*")
        ET.indent(cfg)
        ET.ElementTree(cfg).write(stage / "NuGet.Config")
        self.roles[role] = sorted(allowed)
        return stage, allowed

    def build(self, role, roots, project, flags, action="build", extra=()):
        print(role, flush=True)
        stage, allowed = self.configure(role, roots)
        flags = [project, *flags, "-p:Configuration=Release", "-p:UseSharedCompilation=false",
                 "-p:GeneratePackageOnBuild=false", "-p:BuildInParallel=false", "-m:1", "--disable-build-servers"]
        self.command(stage, "restore", "restore", *flags, "--configfile", stage / "NuGet.Config", "--no-http-cache")
        graph = verify_graph(project.parent / "obj/project.assets.json", stage / "cache", allowed,
                             self.args.source, self.spec["mirrorHashes"])
        self.tools.obs.write(stage / "archives.json", graph)
        shutil.copyfile(project.parent / "obj/project.assets.json", stage / "project.assets.json")
        self.command(stage, action, action, *flags, "--no-restore", *extra)
        return stage

    def pack(self, name):
        tools = self.tools
        root = self.work / "classic"
        directory = root / "src" / name
        flags = ["-p:PackageVersion=" + self.version]
        feed = self.feed
        if name == "Abp.Extension":
            directory = self.work / "private" / name
            flags.append("-p:FrameworkExtensionLine=du")
        elif name in tools.ext.PACKAGES:
            flags.append("-p:PlasticFrameworkCandidate=true")
        elif name in tools.integ.MODULES:
            flags.extend(["-p:RepositoryCommit=" + base.COMMIT,
                          "-p:RepositoryUrl=" + base.REPOSITORY.removesuffix(".git")])
        else:
            feed = root / "feed"
            flags += tools.obs.servicing_flags(root, self.version)
        project = directory / (name + ".csproj")
        self.build(name, self.edges[name], project, flags, "pack", ["-o", feed])
        package = feed / f"Du.{name}.{self.version}.nupkg"
        if name in tools.obs.MODULES:
            item = tools.obs.inspect(root, "Du", name, {"Du": self.version})
            dll = f"lib/net10.0/{name}.dll"
            checked(directory / "bin/Release/net10.0" / Path(dll).name, item["dll"])
            shutil.copyfile(package, self.feed / package.name)
            self.items[name] = dict(file=package.name, sha256=item["package"], asset=dll,
                                    assetSha256=item["dll"], dependencies=item["dependencies"],
                                    symbols=item["symbols"])
        else:
            self.items[name] = tools.ext.verify(package, name, self.version, project, edges=self.edges[name])
        deps = self.items[name]["dependencies"]
        require({k: v for k, v in deps.items() if k.startswith("Du.")} == self.edges[name],
                f"{name} 实际内部依赖不符")

    def extension_tests(self):
        for label, roots in (("FrameworkExtensions.PackageConsumer", ["Du.Abp.Infrastructure", "Du.Abp.Web.Extension"]),
                             ("Zero.Settings.PackageConsumer", ["Du.Abp.Infrastructure"])):
            project = self.work / "classic/test" / label / (label + ".csproj")
            stage = self.build(label, roots, project, ["-p:ExtensionVersion=" + self.version])
            output = project.parent / "bin/Release/net10.0"
            self.command(stage, "run", output / (label + ".dll"))
            for name in self.roles[label]:
                if name[3:] in self.items:
                    item = self.items[name[3:]]
                    checked(output / Path(item["asset"]).name, item["assetSha256"])
        for label, package in TESTS.items():
            project = self.work / "private/tests" / label / (label + ".csproj")
            results = self.work / "stages" / label
            self.build(label, [package], project, [], "test",
                       ["--logger", "trx;LogFileName=tests.trx", "--results-directory", results])
            counts = ET.parse(results / "tests.trx").find(".//{*}Counters")
            require(int(counts.get("total")) > 0 and counts.get("passed") == counts.get("total"),
                    f"{label} 未全数通过")

    def observations(self):
        tools = self.tools
        root = self.work / "classic"
        selected = {k[8:]: value for k, value in self.inputs["sha256"].items() if k.startswith("classic/") and
                    (k[8:] in ("Directory.Build.props", "global.json", "nupkg/TERMS.txt", "nupkg/Observability.targets")
                     or any(k.startswith("classic/src/" + n + "/") for n in tools.obs.MODULES))}
        tools.obs.write(root / "nupkg/inputs.json", dict(base=base.COMMIT, line="Du", version=self.version,
                        frameworkSha256=self.spec["frameworkSha256"], sha256=selected))
        for name in tools.obs.MODULES:
            self.pack(name)
        for choice in ("OpenTelemetry", "Serilog", "Both"):
            modules = tools.obs.MODULES if choice == "Both" else ("Abp." + choice,)
            flags = ["-p:Modules=" + choice, "-p:ObservabilityLine=Du"]
            original = root / "test/Observability.Tests"
            project = original / "Observability.Tests.csproj"
            roots = {key for module in modules for key in self.edges[module]}
            stage = self.build("source-" + choice, roots, project, flags)
            tools.build.verify(stage / "project.assets.json", "Du", {name[4:] for name in modules},
                               framework=self.lock["version"])
            self.command(stage, "run", original / "bin/Release/net10.0/Observability.Tests.dll")
            folder = self.work / "consumers" / choice
            folder.mkdir(parents=True)
            for path in [*original.glob("*.cs"), ROOT / "LoadedModules.cs"]:
                shutil.copyfile(path, folder / path.name)
            xml = ET.parse(project)
            group = xml.find("ItemGroup")
            for ref in group.findall("ProjectReference"):
                group.remove(ref)
            for name in modules:
                ET.SubElement(group, "PackageReference", Include="Du." + name, Version=f"[{self.version}]")
            project = folder / project.name
            xml.write(project)
            role = "package-" + choice
            stage = self.build(role, ["Du." + name for name in modules], project, flags)
            output = folder / "bin/Release/net10.0"
            expected = {n: self.version if n[3:] in self.items else self.lock["version"] for n in self.roles[role]}
            tools.consume.verify_graph(read(output / "Observability.Tests.deps.json")["libraries"], expected)
            self.command(stage, "run", output / "Observability.Tests.dll")
            require(read(stage / "loaded.json") == {name: self.items[name]["assetSha256"] for name in modules},
                    f"{choice} 观测实载不符")

    def execute(self):
        tools = self.tools
        for name in (*tools.integ.MODULES, *tools.ext.PACKAGES):
            self.pack(name)
        self.extension_tests()
        self.observations()
        self.preflight()
        checked(self.args.servicing_input, self.args.input_sha256)
        verify_framework(self.framework, self.spec["frameworkSha256"])
        for name, digest in self.inputs["sha256"].items():
            checked(self.work / name, digest)
        receipt = dict(version=self.version, sdk="10.0.405", packages=self.items, roles=self.roles,
                       inputs=checksum(exact(self.work / "inputs.json")))
        tools.verify_feed(self.feed, receipt)
        tools.obs.write(self.work / "receipt.json", receipt)


def run(args, tools):
    Batch(args, tools).execute()
