"""从已核准的基础和映射批次制备唯一的本地适配器，不发布。"""

import argparse
from hashlib import sha256
import json
from pathlib import Path
import re
import subprocess
import sys
from xml.etree import ElementTree as ET
from zipfile import BadZipFile, ZipFile

from pack_base import check_purpose, check_upstream, purpose_fields
from pack_base import BasePack, INPUTS, PROJECTS, ROOT, TOOLS, check_mirror, pack, require, verify_origin
from pack_integrations import checked

ADAPTER = "Du.Abp.AutoMapper"
ENGINE = "Du.AutoMapper"
COLLECTION = "Du.AutoMapper.Collection"
EXTRA_TOOLS = ("nupkg/pack_adapter.py", "nupkg/pack_integrations.py")


SIGNED_ENGINE = "1eed2eb884ebbb4885874ff48511b86b5e729c1be17257c2dfcb87e90d63a180"


def validate_mit(mapping, date):
    require(mapping[ENGINE]["version"] == "14.0.2" and mapping[ENGINE]["nupkg"]["sha256"] == SIGNED_ENGINE,
            "必须复用签后 Du.AutoMapper 14.0.2")
    require(re.fullmatch(rf"11\.0\.2-preview\.local\.{date}\.[1-9][0-9]*", mapping[COLLECTION]["version"]),
            "集合须为同批本地预发行版本")
    for name, mode, sdk in ((ENGINE, "signed-nuget", "10.0.404"), (COLLECTION, "local-only", pack.SDK)):
        row = mapping[name]
        source = row["source"]
        require(source["mode"] == mode and source["sdk"] == sdk and source["publicRelease"] is (name == ENGINE)
                and source["tfm"] == row["target"] == "net8.0", f"映射来源不符 {name}")


def validate(plan, base, engine):
    require(plan.get("mapperLine", "") in ("", "Mit14"), "未知的统一映射路线")
    mit = plan.get("mapperLine") == "Mit14"
    for upstream, mode in ((base, "local-base"), (engine, "local-only")):
        source = upstream["source"]
        require(source["mode"] == mode and source["publicRelease"] is False and
                source["tfm"] == ("net8.0" if mit and upstream is engine else pack.TFM) and source["sdk"] == pack.SDK, f"上游来源不符 {mode}")
    require(all(base["source"][key] == plan[key] for key in ("commit", "tree", "branch", "version"))
            and base["version"] == plan["version"] and set(base["packages"]) == {"Du." + p for p in PROJECTS},
            "基础批次不符")
    require(set(plan["tools"]) == set(TOOLS + EXTRA_TOOLS) and
            base["source"]["inputs"] == {k: plan["tools"][k] for k in TOOLS}, "上游工具不符")
    batch = re.fullmatch(r"10\.6\.0-preview\.1\.unified\.([0-9]{8})\.[1-9][0-9]*", plan["version"])
    require(batch and all(row["version"] == plan["version"] for row in base["packages"].values()),
            "框架版本不符")
    mapping = engine["packages"]
    require(set(mapping) == {ENGINE, COLLECTION}, "映射引擎或集合缺件")
    check_upstream(plan, base["source"], engine["source"])
    if mit:
        check_upstream(plan, mapping[COLLECTION]["source"])
        validate_mit(mapping, batch[1])
    else:
        for name, version in ((ENGINE, "16.2.0"), (COLLECTION, "13.0.0")):
            require(re.fullmatch(re.escape(f"{version}-unified.{batch[1]}.") + r"[1-9][0-9]*",
                                 mapping[name]["version"]), f"映射批次不符 {name}")
    require(mapping[COLLECTION]["dependencies"] == {ENGINE: f"[{mapping[ENGINE]['version']}]"},
            "集合的引擎边不符")
    upstream = {"Du.Abp": base["packages"]["Du.Abp"], **mapping}
    for name in ("Du.Abp", ENGINE):
        require(not any(map(pack.framework_id, upstream[name]["dependencies"])), f"非预期内部依赖 {name}")
    require(all(re.fullmatch(r"[\w.-]+/[\w.-]+", k) and not pack.framework_id(k.split("/")[0])
                for k in plan["archives"]), "外部源混入框架或映射包")
    return upstream


def worktree_inputs(commit):
    paths = (*INPUTS, "src/Abp.AutoMapper", *TOOLS, *EXTRA_TOOLS)
    listing = pack.git("ls-files", "-z", "--cached", "--others", "--exclude-standard", "--", *paths)
    hashes = {}
    for name in listing.split("\0"):
        if not name:
            continue
        path = ROOT / name
        require(path.resolve() == path and not path.is_symlink(), f"源码路径无效 {name}")
        if path.exists():
            hashes[name] = pack.digest(path)
    tools = {name: hashes.pop(name) for name in TOOLS + EXTRA_TOOLS}
    require(set(INPUTS) <= hashes.keys(), "缺少公共构建文件")
    changes = {}
    previous = set(pack.git("ls-tree", "-rz", "--name-only", commit, "--", *paths).split("\0")) - {""}
    for name, digest in {**hashes, **tools}.items():
        if name not in previous:
            changes[name] = "added"
        elif sha256(subprocess.check_output(["git", "--no-replace-objects", "-C", ROOT,
                                             "show", f"{commit}:{name}"])).hexdigest() != digest:
            changes[name] = "modified"
    changes.update(dict.fromkeys(sorted(previous - hashes.keys() - tools.keys()), "deleted"))
    return dict(files=hashes, tools=tools, changes=changes)


def check_inputs(plan):
    if plan.get("mapperLine") == "Mit14":
        for key, value in worktree_inputs(plan["commit"]).items():
            require(plan[key] == value, f"工作树或工具发生变化 {key}")


def export(destination, files, mit):
    # 本地源码尚未提交，按独立清单固定工作树字节。旧制包文件只读，在副本中隔离其 14/11 注入。
    if not mit:
        names = pack.git("ls-files", "--", "src/Abp.AutoMapper").splitlines()
        require(set(files) == set(INPUTS).union(names), "适配器生产文件集合不符")
    for name, digest in files.items():
        target = destination / name
        target.parent.mkdir(exist_ok=True, parents=True)
        target.write_bytes(checked(ROOT / name, digest))
    targets = destination / "nupkg/next-major-candidate.targets"
    tree = ET.parse(targets)
    groups = [g for g in tree.findall("ItemGroup") if "'Abp.AutoMapper'" in g.get("Condition", "")]
    require(len(groups) == 1, "无法识别历史映射制包规则")
    tree.getroot().remove(groups[0])
    tree.write(targets, encoding="utf-8")


class AdapterPack(BasePack):
    def __init__(self, options, plan, upstream):
        super().__init__(options, {**plan, "projects": {"Du." + p: {"dependencies": {}} for p in PROJECTS}})
        edges = {name: f"[{row['version']}]" for name, row in upstream.items()}
        self.plan["projects"][ADAPTER] = {"assets": list(plan["archives"])}
        self.packages = {}
        config = ET.parse(self.config)
        mapping = config.find("./packageSourceMapping/packageSource[@key='base']")
        mapping.clear()
        mapping.set("key", "base")
        for name, deps in (("Du.Abp", {}), (ENGINE, {}), (COLLECTION, {ENGINE: edges[ENGINE]}), (ADAPTER, edges)):
            version = self.version if name == ADAPTER else upstream[name]["version"]
            self.versions[name] = version
            self.packages[name] = dict(version=version, sourceProject=f"src/{name[3:]}/{name[3:]}.csproj",
                                       dependencies=deps, target=pack.TFM, source="next-major-local")
            ET.SubElement(mapping, "package", pattern=name)
        config.write(self.config, encoding="utf-8")
        self.unified = ("-p:DuUnified=true", "-p:DuUnifiedFrameworkVersion=" + self.version,
                        "-p:DuUnifiedEngineVersion=" + self.versions[ENGINE],
                        "-p:DuUnifiedCollectionVersion=" + self.versions[COLLECTION])
        self.mit = plan.get("mapperLine") == "Mit14"
        if self.mit:
            self.unified += ("-p:DuUnifiedMapperLine=Mit14",)
            self.enable_local_symbols()
        else:
            self.extra_properties += ("-p:EmbedAllSources=true",)
        self.extra_properties += (*self.unified, "-p:DuUnifiedPack=true")

    def verify_assets(self, assets, expected, products):
        if not self.mit:
            return super().verify_assets(assets, expected, products)
        # 历史制包器要求所有本地包均为 net10.0。这里逐项核两种目标和同一份受控源。
        data = pack.read(assets)
        require(set(data["targets"]) == {pack.TFM} and list(map(Path, data["packageFolders"])) == [self.cache]
                and set(data["project"]["restore"]["sources"]) == {str(self.feed), self.public_source},
                f"{assets} 目标、缓存或来源不符")
        direct = data["project"]["frameworks"][pack.TFM]["dependencies"]
        require({k: v["version"] for k, v in direct.items() if pack.framework_id(k)} ==
                {k: f"[{self.versions[k]}, {self.versions[k]}]" for k in expected}, "适配器直接引用漂移")
        graph = data["targets"][pack.TFM]
        require(graph.keys() == data["libraries"].keys() ==
                set(self.plan["archives"]).union(f"{k}/{self.versions[k]}" for k in expected), "适配器闭包不符")
        providers = {f"{k[3:]}.dll".casefold(): k for k in expected}
        consumed = {}
        for key, item in graph.items():
            name, version = key.split("/")
            require(item["type"] == "package" and data["libraries"][key]["path"] == key.lower(),
                    f"{key} 非核准包路径")
            for group in ("compile", "runtime", "runtimeTargets"):
                for path in item.get(group, {}):
                    owner = providers.get(Path(path).name.casefold())
                    require(not owner or owner == name, f"{key} 意外提供 {owner} 的资产 {path}")
            directory = self.cache / key.lower()
            archive = directory / (key.lower().replace("/", ".") + ".nupkg")
            source = pack.read(directory / ".nupkg.metadata")["source"]
            if name not in expected:
                require(source == self.public_source and pack.digest(archive) == self.plan["archives"][key],
                        f"{key} 外部归档或来源漂移")
                continue
            row = products[name]
            asset = row["dll"]["path" if name == "Du.Abp" else "member"]
            digest = row["nupkg"]["sha256"]
            require(source == str(self.feed) and pack.digest(archive) == digest and
                    set(item["compile"]) == set(item["runtime"]) == {asset} and
                    pack.digest(directory / asset) == row["dll"]["sha256"], f"{key} 受控归档、资产或来源漂移")
            consumed[name] = dict(version=version, source=source, asset=asset, sha256=digest)
        return consumed

    def evaluate(self, name, project, label, properties):
        if label == "normal-evaluation":
            properties = (*properties, *self.unified)
        result = super().evaluate(name, project, label, properties)
        require(result["Properties"]["RootNamespace"] == "Abp", "适配器根命名空间不符")
        return result

    def verify_sources(self, rows):
        super().verify_sources(rows)
        for row in rows:
            if row["source"] != "generated":
                path = row["name"].removeprefix("/_/")
                require(row["source"] == "embedded" and row["algorithm"] == "sha256" and
                        self.plan["files"].get(path) == row["hash"], f"嵌入源码不符 {path}")

    def produce(self, upstream):
        for name, row in upstream.items():
            parent = (self.options.base if name == "Du.Abp" else self.options.engine).parent
            archive = parent / row["nupkg"]["path"]
            require(archive.resolve().is_relative_to(parent) and archive.name == f"{name}.{row['version']}.nupkg",
                    f"上游归档路径不符 {name}")
            target = self.feed / archive.name
            target.write_bytes(checked(archive, row["nupkg"]["sha256"]))
            with ZipFile(target) as z:
                dll = row["dll"]
                if self.mit:
                    spec = pack.nuspec(z, pack.package_entries(z))
                    if name == "Du.Abp":
                        pack.verify_notice(spec, bool(self.options.purpose), self.options.local_preflight)
                    deps = spec.findall("{*}dependencies/{*}group/{*}dependency")
                    require(spec.findtext("{*}id") == name and spec.findtext("{*}version") == row["version"]
                            and len(deps) == len(row["dependencies"]) and
                            {d.get("id"): d.get("version") for d in deps} == row["dependencies"],
                            f"上游包身份或精确边不符 {name}")
                mapped = self.mit and name in (ENGINE, COLLECTION)
                asset = dll["member" if mapped else "path"]
                tfm = "net8.0" if mapped else pack.TFM
                require(asset == f"lib/{tfm}/{name[3:]}.dll" and
                        sha256(z.read(asset)).hexdigest() == dll["sha256"], f"上游 DLL 不符 {name}")
        export(self.projects, self.plan["files"], self.mit)
        readme = self.projects / "nupkg/README.next-major-package.md"
        purpose = pack.INTERNAL_NOTICE if self.options.purpose else "仅供本地研发，禁止分发。"
        readme.write_text(f"# Du ABP {self.version}\n\n本地适配器。基于 {self.commit} 与清单 "
                          f"{self.options.input_sha256} 的工作树，源码嵌入符号。{purpose}\n",
                          encoding="utf-8")
        files = {p.relative_to(self.projects).as_posix(): pack.digest(p)
                 for p in self.projects.rglob("*") if p.is_file()}
        pack.write(self.root / "export.json", files)
        require(self.run("sdk", "--version").decode().strip() == pack.SDK, "SDK 版本不符")
        self.prepare_tool()
        item = self.pack("Abp.AutoMapper", upstream, None)
        require(item["dependencies"] == self.packages[ADAPTER]["dependencies"] and
                item["inspection"]["assembly"] == dict(name="Abp.AutoMapper", version="10.5.1.0",
                                                       culture="neutral", publicKeyToken=None),
                "适配器依赖或程序集身份漂移")
        if self.mit:
            require(not item["inspection"]["sourceLink"]["documents"], "工作树不得声明远程映射")
            check_inputs(self.plan)
        for name, digest in files.items():
            checked(self.projects / name, digest)
        for name, digest in {**self.plan["files"], **self.plan["tools"]}.items():
            checked(ROOT / name, digest)
        verify_origin(self.plan)
        parent = self.output / "upstream"
        parent.mkdir()
        for row in upstream.values():
            path = self.feed / Path(row["nupkg"]["path"]).name
            checked(path, row["nupkg"]["sha256"])
            path.rename(parent / path.name)
        for field, folder in (("nupkg", self.feed), ("snupkg", self.symbols)):
            require({p.name: pack.digest(p) for p in folder.iterdir()} ==
                    {item[field]["name"]: item[field]["sha256"]}, f"{field} 归档变化")
        pack.write(self.root / "manifest.json", dict(**purpose_fields(self.plan), inputSha256=self.options.input_sha256,
                   exportSha256=pack.digest(self.root / "export.json"), packages={ADAPTER: item}))


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ("input", "base", "engine", "mirror", "output"):
        parser.add_argument("--" + name, type=Path, required=True)
    parser.add_argument("--purpose", choices=[pack.INTERNAL], help="显式选择内部生产候选，省略则沿用预验")
    parser.add_argument("--input-sha256", required=True)
    options = parser.parse_args()
    try:
        plan = json.loads(checked(options.input, options.input_sha256))
        base = json.loads(checked(options.base, plan["baseSha256"]))
        engine = json.loads(checked(options.engine, plan["engineSha256"]))
        upstream = validate(plan, base, engine)
        verify_origin(plan)
        check_inputs(plan)
        for name in EXTRA_TOOLS:
            checked(ROOT / name, plan["tools"][name])
        check_mirror(options.mirror, plan["archives"])
        check_purpose(options, plan)
        options.branch, options.dotnet = plan["branch"], "dotnet"
        AdapterPack(options, plan, upstream).produce(upstream)
    except (OSError, KeyError, ValueError, BadZipFile, subprocess.CalledProcessError) as error:
        print(error, file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
