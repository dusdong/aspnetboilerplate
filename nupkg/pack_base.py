"""显式制备十个基础候选包。旧预发布与服务补丁入口保持独立。"""

import argparse
from hashlib import sha1, sha256
import importlib.util
import json
import os
from pathlib import Path
import re
import subprocess
import sys
from xml.etree import ElementTree as ET

from next_major_symbols import CORE, REPOSITORY, TFM

SPEC = importlib.util.spec_from_file_location("next_major", Path(__file__).with_name("pack-next-major.py"))
pack = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(pack)

ROOT = pack.ROOT
require = pack.require
PROJECTS = (*CORE, "Abp.Castle.Log4Net", "Abp.AspNetCore.SignalR", "Abp.Zero.Common",
            "Abp.ZeroCore", "Abp.ZeroCore.EntityFrameworkCore")
INPUTS = ("Directory.Build.props", "common.props", "configureawait.props", "global.json",
          "LICENSE.md", "nupkg/abp_nupkg.png", "nupkg/next-major-candidate.targets")
TOOLS = ("nupkg/pack_base.py", "nupkg/pack-next-major.py", "nupkg/next_major_symbols.py",
         "nupkg/inspect-next-major.cs")


def purpose_fields(plan):
    if "purpose" not in plan:
        return {}
    require(plan["purpose"] == pack.INTERNAL and plan.get("mapperLine") == "Mit14", "用途或映射路线不符")
    return {"purpose": pack.INTERNAL}


def check_purpose(options, plan):
    require(options.purpose == purpose_fields(plan).get("purpose"), "命令用途与清单不符")
    options.local_preflight = options.purpose is None


def check_upstream(plan, *sources):
    purpose = purpose_fields(plan)
    for source in sources:
        require(("purpose" in source) == bool(purpose) and source.get("purpose") == purpose.get("purpose"),
                "上游用途不符")


def validate(plan):
    if purpose_fields(plan):
        require("worktree" in plan, "内部用途须核工作树")
    version = plan["version"]
    require(re.fullmatch(r"10\.6\.0-preview\.1\.unified\.[0-9]{8}\.[1-9][0-9]*", version), "基础包版本不符")
    require(set(plan["projects"]) == {"Du." + p for p in PROJECTS}, "基础包集合不符")
    require(set(plan["tools"]) == set(TOOLS), "工具集合不符")
    resolved = set()
    available = set()
    for project in PROJECTS:
        name = "Du." + project
        row = plan["projects"][name]
        require(row["dependencies"].keys() <= available and
                all(edge == f"[{version}]" for edge in row["dependencies"].values()),
                f"{name} 内部边或顺序不符")
        require(not any(pack.framework_id(k) for k in row["external"]), f"{name} 非预期框架依赖")
        resolved.update(row["assets"])
        available.add(name)
    require(resolved == plan["archives"].keys(), "外部资产集合不符")
    for identity in resolved:
        require(re.fullmatch(r"[\w.-]+/[\w.-]+", identity) and not pack.framework_id(identity.split("/")[0]),
                f"禁止的外部资产 {identity}")


def verify_origin(plan):
    require(pack.git("rev-parse", "HEAD") == plan["commit"] and
            pack.git("rev-parse", "HEAD^{tree}") == plan["tree"] and
            pack.git("symbolic-ref", "HEAD") == plan["branch"] and
            pack.git("remote", "get-url", "origin").removesuffix(".git") == REPOSITORY.removesuffix(".git"),
            "生产提交、树、分支或来源不符")
    for name in TOOLS:
        path = ROOT / name
        require(path.resolve() == path and pack.digest(path) == plan["tools"][name], f"制包工具漂移 {name}")


def export_source(destination, commit):
    # 只导出提交中指定的工程和构建文件，不让工作树中的其他脚本参与求值。
    tree = subprocess.check_output(["git", "--no-replace-objects", "-C", ROOT, "ls-tree", "-rz", commit,
                                    "--", *INPUTS, *("src/" + name for name in PROJECTS)])
    hashes = {}
    for record in tree.decode().split("\0")[:-1]:
        info, name = record.split("\t", 1)
        mode, kind, oid = info.split()
        source = ROOT / name
        require(kind == "blob" and mode in ("100644", "100755") and source.resolve() == source,
                f"源码路径无效 {name}")
        data = source.read_bytes()
        require(sha1(b"blob %d\0" % len(data) + data).hexdigest() == oid, f"构建输入漂移 {name}")
        target = destination / name
        target.parent.mkdir(parents=True, exist_ok=True)
        target.write_bytes(data)
        hashes[name] = sha256(data).hexdigest()
    require(set(INPUTS) <= set(hashes), "缺少构建输入")
    return hashes


def worktree_inputs(commit, destination=None):
    """按生产路径比对基点和实际文件集合，删除项不从 Git 补回。"""
    paths = (*INPUTS, *("src/" + name for name in PROJECTS))
    git = ["git", "--no-replace-objects", "-C", ROOT]
    tree = subprocess.check_output([*git, "ls-tree", "-rz", commit, "--", *paths])
    blobs = {}
    for record in tree.decode().split("\0")[:-1]:
        info, name = record.split("\t", 1)
        mode, kind, oid = info.split()
        require(kind == "blob" and mode in ("100644", "100755"), f"基点路径无效 {name}")
        blobs[name] = oid
    listing = subprocess.check_output([*git, "ls-files", "-z", "--cached", "--others",
                                       "--exclude-standard", "--", *paths])
    hashes = {}
    changes = {}
    for name in sorted(set(listing.decode().split("\0")[:-1])):
        source = ROOT / name
        require(source.resolve() == source and not source.is_symlink(), f"源码路径无效 {name}")
        if not source.exists():
            continue
        require(source.is_file(), f"非普通文件 {name}")
        data = source.read_bytes()
        hashes[name] = sha256(data).hexdigest()
        if name not in blobs:
            changes[name] = "added"
        elif sha1(b"blob %d\0" % len(data) + data).hexdigest() != blobs[name]:
            changes[name] = "modified"
        if destination is not None:
            target = destination / name
            target.parent.mkdir(parents=True, exist_ok=True)
            with target.open("xb") as output:
                output.write(data)
    require(set(INPUTS) <= hashes.keys(), "缺少构建输入")
    changes.update(dict.fromkeys(sorted(blobs.keys() - hashes.keys()), "deleted"))
    return {"files": hashes, "changes": changes}


def verify_worktree(plan, destination=None):
    actual = worktree_inputs(plan["commit"], destination)
    require(actual == plan["worktree"], "工作树内容、增删项或基点差异漂移")
    return actual["files"]


def check_mirror(folder, archives):
    require(folder.is_absolute() and folder.resolve() == folder, "离线源必须为无链接绝对路径")
    names = {key.lower().replace("/", ".") + ".nupkg": digest for key, digest in archives.items()}
    require(len(names) == len(archives) and set(names) == {p.name for p in folder.iterdir()}, "离线源缺包或混批")
    for name, digest in names.items():
        path = folder / name
        require(path.resolve() == path and pack.digest(path) == digest, f"离线包漂移 {name}")


class BasePack(pack.Pack):
    def __init__(self, options, plan):
        self.options = options
        self.plan = plan
        self.commit = plan["commit"]
        self.version = plan["version"]
        self.public_source = str(options.mirror)
        self.output = options.output.absolute()
        require(self.output.resolve() == self.output and not self.output.is_relative_to(ROOT)
                and not self.output.is_relative_to(options.mirror), "请使用独立的新输出目录")
        self.output.mkdir()
        self.feed = self.output / "feed"
        self.symbols = self.output / "symbols"
        self.root = self.output / "base"
        self.projects = self.root / "source"
        self.cache = self.root / "packages"
        self.config = self.root / "NuGet.Config"
        self.packages = {"Du." + name: dict(version=self.version, sourceProject=f"src/{name}/{name}.csproj",
                         target=TFM, source="next-major-local", dependencies=plan["projects"]["Du." + name]["dependencies"])
                         for name in PROJECTS}
        self.versions = dict.fromkeys(self.packages, self.version)
        self.extra_properties = ("-p:DuLocalServicing=true", "-p:EnableSourceControlManagerQueries=false",
                                 "-p:BuildInParallel=false", "-p:SourceRevisionId=" + self.commit)
        if getattr(options, "purpose", None):
            self.extra_properties += ("-p:DuUnifiedPurpose=" + options.purpose,)
        for folder in (self.feed, self.symbols, self.projects, self.root / "logs", self.root / "staging", self.root / "tmp"):
            folder.mkdir(parents=True)
        self.env = {**os.environ, "DOTNET_CLI_HOME": str(self.root / "home"), "TMPDIR": str(self.root / "tmp"),
                    "NUGET_PACKAGES": str(self.cache), "NUGET_HTTP_CACHE_PATH": str(self.root / "http"),
                    "NUGET_PLUGINS_CACHE_PATH": str(self.root / "plugins"), "NUGET_SCRATCH": str(self.root / "scratch"),
                    "MSBUILDDISABLENODEREUSE": "1", "DOTNET_CLI_TELEMETRY_OPTOUT": "1", "DOTNET_NOLOGO": "1"}
        config = ET.Element("configuration")
        sources = ET.SubElement(config, "packageSources")
        mapping = ET.SubElement(config, "packageSourceMapping")
        for node in (sources, mapping, ET.SubElement(config, "fallbackPackageFolders")):
            ET.SubElement(node, "clear")
        for key, directory, ids in (("base", self.feed, self.packages),
                                    ("external", options.mirror, {n.split("/")[0] for n in plan["archives"]})):
            ET.SubElement(sources, "add", key=key, value=str(directory))
            rule = ET.SubElement(mapping, "packageSource", key=key)
            for name in sorted(ids):
                ET.SubElement(rule, "package", pattern=name)
        ET.ElementTree(config).write(self.config, encoding="utf-8")

    def enable_local_symbols(self):
        # 保留历史检查器的 Source Link 结构校验，但工作树没有可声明的远程映射。
        empty = self.root / "local-sources.json"
        pack.write(empty, {"documents": {}})
        self.extra_properties += ("-p:EmbedAllSources=true", "-p:EnableSourceLink=false", f"-p:SourceLink={empty}")

    def verify_sources(self, rows):
        if "worktree" not in self.plan:
            return super().verify_sources(rows)
        for row in rows:
            if row["source"] == "generated":
                continue
            name = (row["name"] or "").removeprefix("/_/")
            require(row["source"] == "embedded" and row["algorithm"] == "sha256" and
                    self.plan["worktree"]["files"].get(name) == row["hash"], f"工作树嵌入源码不符 {name}")

    def verify_assets(self, assets, expected, products):
        consumed = super().verify_assets(assets, expected, products)
        data = pack.read(assets)
        name = "Du." + Path(data["project"]["restore"]["projectPath"]).stem
        external = {k for k in data["libraries"] if k.split("/")[0] not in self.packages}
        require(external == set(self.plan["projects"][name]["assets"]), f"{name} 外部解析图不符")
        for identity in external:
            item = data["libraries"][identity]
            folder = self.cache / item["path"]
            archive = folder / (identity.lower().replace("/", ".") + ".nupkg")
            require(folder.resolve().is_relative_to(self.cache) and
                    pack.read(folder / ".nupkg.metadata")["source"] == self.public_source and
                    pack.digest(archive) == self.plan["archives"][identity], f"{identity} 来源或摘要不符")
        return consumed

    def produce(self):
        raw = self.options.core_baseline.read_bytes()
        require(sha256(raw).hexdigest() == self.plan["coreBaselineSha256"], "基线摘要不符")
        baseline = json.loads(raw)
        require(set(baseline) == {"Du." + n for n in CORE}, "五核心基线不完整")
        notice = ""
        if "worktree" in self.plan:
            files = verify_worktree(self.plan, self.projects)
            self.enable_local_symbols()
            if self.options.purpose:
                self.extra_properties += ("-p:DuUnified=true", "-p:DuUnifiedMapperLine=Mit14")
            notice = (f"\n本机未提交源码，仓库提交 {self.commit} 仅为基点。"
                      f"输入清单 SHA-256 为 {self.options.input_sha256}，实际源码嵌入配套符号。\n")
        else:
            files = export_source(self.projects, self.commit)
        readme = self.projects / "nupkg/README.next-major-package.md"
        purpose = pack.INTERNAL_NOTICE if self.options.purpose else "仅限本地基础包验收，禁止发行。"
        readme.write_text(f"# Du ABP {self.version}\n\n{purpose}\n{notice}", encoding="utf-8")
        files[readme.relative_to(self.projects).as_posix()] = pack.digest(readme)
        pack.write(self.root / "export.json", files)
        sdk = self.run("sdk", "--version").decode().strip()
        require(sdk == pack.SDK, "SDK 版本不符")
        self.prepare_tool()
        products = {}
        for project in PROJECTS:
            name = "Du." + project
            item = self.pack(project, products, baseline.get(name))
            row = self.plan["projects"][name]
            require(item["dependencies"] == {**row["dependencies"], **row["external"]}, f"{name} 依赖声明漂移")
            if "worktree" in self.plan:
                require(not item["inspection"]["sourceLink"]["documents"], f"{name} 工作树不得使用远程映射")
            products[name] = item
        verify_origin(self.plan)
        for name, digest in files.items():
            require(pack.digest(self.projects / name) == digest, f"制备期间导出变化 {name}")
            if name != readme.relative_to(self.projects).as_posix():
                require(pack.digest(ROOT / name) == digest, f"制备期间构建输入变化 {name}")
        for field, folder in (("nupkg", self.feed), ("snupkg", self.symbols)):
            expected = {row[field]["name"]: row[field]["sha256"] for row in products.values()}
            require({p.name: pack.digest(p) for p in folder.iterdir()} == expected, f"{field} 归档变化")
        source = dict(mode="local-base", publicRelease=False, version=self.version, sdk=sdk, tfm=TFM,
                      commit=self.commit, tree=self.plan["tree"], branch=self.plan["branch"], repository=REPOSITORY,
                      inputs=self.plan["tools"], inputSha256=self.options.input_sha256,
                      exportSha256=pack.digest(self.root / "export.json"), coreBaselineSha256=self.plan["coreBaselineSha256"])
        if "worktree" in self.plan:
            verify_worktree(self.plan)
            source.update(**purpose_fields(self.plan), inputMode="worktree", commitRole="baseline", changes=self.plan["worktree"]["changes"])
        pack.write(self.root / "manifest.json", dict(source=source, packages=products))


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ("input", "core-baseline", "mirror", "output"):
        parser.add_argument("--" + name, type=Path, required=True)
    parser.add_argument("--purpose", choices=[pack.INTERNAL], help="显式选择内部生产候选，省略则沿用预验")
    parser.add_argument("--input-sha256", required=True)
    parser.add_argument("--worktree", action="store_true", help="使用清单逐件核准的本机工作树输入")
    parser.add_argument("--dotnet", default="dotnet")
    options = parser.parse_args()
    try:
        raw = options.input.read_bytes()
        require(sha256(raw).hexdigest() == options.input_sha256, "输入清单摘要不符")
        plan = json.loads(raw)
        validate(plan)
        verify_origin(plan)
        require(options.worktree == ("worktree" in plan), "工作树开关与清单不符")
        if options.worktree:
            verify_worktree(plan)
        check_mirror(options.mirror, plan["archives"])
        options.branch = plan["branch"]
        check_purpose(options, plan)
        BasePack(options, plan).produce()
    except (ValueError, OSError, KeyError, subprocess.CalledProcessError) as error:
        print(error, file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
