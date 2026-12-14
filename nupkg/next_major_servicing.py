"""本地补丁制备。固定历史 Git 树，只允许经核准的版本与制包工具叠加。"""

import json
from hashlib import sha1, sha256
from io import BytesIO
from pathlib import Path
import re
import shutil
import subprocess

from next_major_symbols import CORE, MODULES, REPOSITORY, VERSION

ROOT = Path(__file__).resolve().parents[1]
COMMIT = "311742f31181f4f18630df0d4f2e8d767572b1b8"
TREE = "221e6a2d909667ee6f3ed2834eef13bf612c81b1"
REF = "refs/heads/codex/update-dotnet10-servicing-packages"
ARCHIVE = "8af071f5c2c85f339e80750d29238a0333ddcd569660aa0221fd9f4b3e6c87bf"
TOOLS = ("nupkg/pack-next-major.py", "nupkg/next_major_servicing.py", "nupkg/next-major-candidate.targets",
         "nupkg/next_major_symbols.py", "nupkg/inspect-next-major.cs", "nupkg/README.next-major-package.md")
PROBE = ("AutoMapperProbe.csproj", "ProbeModule.cs", "Program.cs", "Projection.cs", "projection-columns.json")
BUILD_INPUTS = {"Directory.Build.props", "common.props", "configureawait.props", "NuGet.Config",
                "global.json", "LICENSE.md", "nupkg/abp_nupkg.png", "nupkg/plastic-framework-extension.props"}


def require(ok, message):
    if not ok:
        raise ValueError(message)


def checksum(data):
    return sha256(data).hexdigest()


def exact(path):
    require(path.resolve() == path.absolute() and path.is_file(), f"输入必须是普通文件且不能经由链接：{path}")
    return path.read_bytes()


def git(*args, data=None):
    return subprocess.check_output(["git", "--no-replace-objects", "-C", ROOT, *args], input=data)


def check_source(name, digest):
    if name.startswith(("src/", "test/")) or name in BUILD_INPUTS:
        require(checksum(exact(ROOT / name)) == digest, f"{name} 构建输入漂移")


def mapping(archive, version):
    require(checksum(archive) == ARCHIVE, "原映射摘要不符")
    require(re.fullmatch(re.escape(VERSION) + r"\.servicing\.[0-9]{8}\.[1-9][0-9]*", version), "本地版本格式不符")
    plan = json.loads(archive)
    plan.update(plannedVersion=version, baseFrameworkCommit=COMMIT)
    for row in plan["candidatePackages"].values():
        row["version"] = version
        for name in row["dependencies"]:
            if name.startswith("Du.Abp"):
                row["dependencies"][name] = f"[{version}]"
    return plan


def snapshot(destination, inventory, tools):
    require(set(tools) == set(TOOLS), "制包工具清单不符")
    tracked = git("ls-tree", "-rz", COMMIT).split(b"\0")[:-1]
    require(len(tracked) == len(inventory), "基线文件数不符")
    # 基线始终读 Git，避免把交接说明和下游制包脚本误作本阶段的工作树输入。
    request = b"".join(entry.split(b"\t", 1)[0].split()[2] + b"\n" for entry in tracked)
    stream = BytesIO(git("cat-file", "--batch", data=request))
    files = {}
    for record in tracked:
        info, name = record.decode().split("\t", 1)
        mode, kind, blob = info.split()
        require(kind == "blob" and mode in ("100644", "100755") and name in inventory, "Git 树或清单不符")
        old, new = inventory[name]
        oid, kind, size = stream.readline().decode().split()
        require(oid == blob and kind == "blob", f"{name} Git 对象不符")
        source = stream.read(int(size))
        require(stream.read(1) == b"\n", f"{name} Git 内容不完整")
        require(sha1(b"blob %d\0" % len(source) + source).hexdigest() == blob and checksum(source) == old,
                f"{name} 基线漂移")
        if old != new:
            require((name.startswith(("src/", "test/")) and name.endswith(".csproj")) or
                    name == "nupkg/plastic-framework-extension.props", f"不允许叠加 {name}")
            source = re.sub(rb'(<PackageReference (?:Include|Update)="(?:Microsoft|System)\.[^"]+" Version=")'
                            rb'10\.0\.(?:7|10|15)"', rb'\g<1>10.0.16"', source)
            require(checksum(source) == new, f"{name} 非核准版本叠加")
        check_source(name, new)
        files[name] = source
    for name in TOOLS:
        files[name] = exact(ROOT / name)
        require(checksum(files[name]) == tools[name], f"{name} 工具漂移")
    files["nupkg/README.next-major-package.md"] = (
        "本地服务补丁候选，禁止发行。仓库提交仅标识原始源码，工程与工具叠加见本批输入清单。\n".encode()
    )
    destination.mkdir()
    for name, data in files.items():
        file = destination / name
        file.parent.mkdir(parents=True, exist_ok=True)
        file.write_bytes(data)
    return {name: checksum(data) for name, data in files.items()}


def local_pack(base, options):
    raw = exact(options.servicing_input)
    require(checksum(raw) == options.input_sha256, "本地输入摘要不符")
    spec = json.loads(raw)
    version = spec["version"]
    require(options.commit == COMMIT and options.branch == REF and git("rev-parse", "HEAD").decode().strip() == COMMIT
            and git("symbolic-ref", "HEAD").decode().strip() == REF
            and git("rev-parse", "HEAD^{tree}").decode().strip() == TREE
            and git("remote", "get-url", "origin").decode().strip().removesuffix(".git") == REPOSITORY.removesuffix(".git")
            and not git("diff", "--cached", "--name-only"), "基线、来源、分支或暂存状态不同")
    expected = mapping(exact(Path(spec["archive"])), version)
    require(json.loads(exact(options.mapping)) == expected, "本地映射与原映射或申请版本不符")
    require(checksum(exact(options.core_baseline)) == expected["coreBaselineSha256"], "契约基线漂移")
    manifest = exact(Path(spec["inventory"]))
    require(checksum(manifest) == spec["inventorySha256"], "工程清单摘要不符")
    mirror = Path(spec["mirror"])
    require(mirror.is_absolute() and mirror.resolve() == mirror and mirror.is_dir(), "补丁离线源路径不符")
    out = options.output.absolute()
    require(out.resolve() == out and not out.is_relative_to(ROOT) and not out.is_relative_to(mirror), "输出路径不符")
    if options.scope == "core":
        require(not options.previous_sha256, "核心阶段不应指定前序摘要")
        out.mkdir()
    else:
        prev = "core" if options.scope == "modules" else "modules"
        data = exact(out / prev / "manifest.json")
        require(checksum(data) == options.previous_sha256, "前序阶段摘要不符")
        rows = json.loads(data)["packages"]
        names = CORE if prev == "core" else (*CORE, *MODULES)
        require(set(rows) == {"Du." + name for name in names}, "前序包集合不符")
        for folder, kind in (("feed", "nupkg"), ("symbols", "snupkg")):
            paths = {f"{name}.{version}.{kind}" for name in rows}
            require(paths == {f.name for f in (out / folder).iterdir()}, f"{folder} 存在混批或缺件")
            for name, row in rows.items():
                filename = f"{name}.{version}.{kind}"
                require(row[kind]["name"] == filename and checksum(exact(out / folder / filename)) == row[kind]["sha256"],
                        f"{filename} 前序归档漂移")

    class Local(base):
        public_source = str(mirror)
        sqlite_version = "10.0.16"
        extra_properties = ("-p:DuLocalServicing=true", "-p:EnableSourceControlManagerQueries=false",
                            "-p:BuildInParallel=false", "-p:SourceRevisionId=" + COMMIT,
                            "-p:PackageReleaseNotes=本地服务补丁候选，禁止发行。")

        def source_proof(self):
            self.commit = COMMIT
            self.projects = self.root / "source"
            files = snapshot(self.projects, json.loads(manifest), spec["tools"])
            sdk = self.run("sdk", "--version").decode().strip()
            require(sdk == "10.0.405", "SDK 与冻结输入不符")
            self.proof = dict(mode="local-servicing", version=self.version, sdk=sdk, tfm="net10.0",
                              commit=COMMIT, tree=TREE, branch=REF, repository=REPOSITORY, toolCommit=None,
                              inputs=spec["tools"], inputSha256=options.input_sha256,
                              mappingSha256=checksum(exact(options.mapping)), inventorySha256=checksum(manifest),
                              coreBaselineSha256=expected["coreBaselineSha256"],
                              exportSha256=checksum(json.dumps(files, sort_keys=True).encode()))
            self.files = files
            for name, obj in (("source", self.proof), ("export", files), ("candidate-mapping", expected)):
                (self.root / (name + ".json")).write_text(json.dumps(obj, indent=2, ensure_ascii=False) + "\n")
            shutil.copyfile(options.core_baseline, self.root / "core-baseline.json")

        def verify_assets(self, assets, expected_ids, products):
            used = super().verify_assets(assets, expected_ids, products)
            graph = json.loads(exact(assets))
            for name, row in graph["libraries"].items():
                folder = self.cache / row["path"]
                require(folder.resolve().is_relative_to(self.cache), "缓存路径越界")
                if name.split("/")[0] not in self.packages:
                    archive = name.lower().replace("/", ".") + ".nupkg"
                    require(json.loads(exact(folder / ".nupkg.metadata"))["source"] == self.public_source
                            and checksum(exact(folder / archive)) == spec["mirrorHashes"][archive],
                            f"{name} 来源或摘要不符")
            return used

        def mapping_probe(self, products):
            probe = self.options.consumer_repo / "validation/automapper"
            digests = {name: checksum(exact(probe / name)) for name in PROBE}
            require(digests == spec["consumerFiles"], "映射探针输入不符")
            super().mapping_probe(products)
            for name, digest in digests.items():
                require(checksum(exact(self.root / "consumer" / name)) == digest, f"{name} 映射探针漂移")

        def produce(self):
            super().produce()
            require(exact(options.servicing_input) == raw and exact(Path(spec["inventory"])) == manifest
                    and checksum(exact(options.mapping)) == self.proof["mappingSha256"]
                    and checksum(exact(options.core_baseline)) == expected["coreBaselineSha256"],
                    "制备期间输入清单、映射或契约基线变化")
            for name, value in self.files.items():
                check_source(name, value)
                require(checksum(exact(self.projects / name)) == value, f"制备期间输入变化：{name}")
            for name in TOOLS:
                require(checksum(exact(ROOT / name)) == spec["tools"][name], f"工具变化：{name}")

    Local.version = version
    return Local(options)
