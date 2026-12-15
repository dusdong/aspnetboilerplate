"""从已核准的基础和映射批次制备唯一的本地适配器，不发布。"""

import argparse
from hashlib import sha256
import json
from pathlib import Path
import re
import subprocess
import sys
from xml.etree import ElementTree as ET
from zipfile import ZipFile

from pack_base import BasePack, INPUTS, PROJECTS, ROOT, TOOLS, check_mirror, pack, require, verify_origin
from pack_integrations import checked

ADAPTER = "Du.Abp.AutoMapper"
ENGINE = "Du.AutoMapper"
COLLECTION = "Du.AutoMapper.Collection"
EXTRA_TOOLS = ("nupkg/pack_adapter.py", "nupkg/pack_integrations.py")


def validate(plan, base, engine):
    for upstream, mode in ((base, "local-base"), (engine, "local-only")):
        source = upstream["source"]
        require(source["mode"] == mode and source["publicRelease"] is False and
                source["tfm"] == pack.TFM and source["sdk"] == pack.SDK, f"上游来源不符 {mode}")
    require(all(base["source"][key] == plan[key] for key in ("commit", "tree", "branch", "version"))
            and base["version"] == plan["version"] and set(base["packages"]) == {"Du." + p for p in PROJECTS},
            "基础批次不符")
    require(set(plan["tools"]) == set(TOOLS + EXTRA_TOOLS) and
            base["source"]["inputs"] == {k: plan["tools"][k] for k in TOOLS}, "上游工具不符")
    batch = re.fullmatch(r"10\.6\.0-preview\.1\.unified\.([0-9]{8})\.[1-9][0-9]*", plan["version"])
    require(batch and base["packages"]["Du.Abp"]["version"] == plan["version"], "框架版本不符")
    mapping = engine["packages"]
    require(set(mapping) == {ENGINE, COLLECTION}, "映射引擎或集合缺件")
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


def export(destination, files):
    # 本地源码尚未提交，按独立清单固定工作树字节。旧制包文件只读，在副本中隔离其 14/11 注入。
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
        self.extra_properties += (*self.unified, "-p:DuUnifiedPack=true", "-p:EmbedAllSources=true")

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
                require(dll["path"] == f"lib/net10.0/{name[3:]}.dll" and
                        sha256(z.read(dll["path"])).hexdigest() == dll["sha256"], f"上游 DLL 不符 {name}")
        export(self.projects, self.plan["files"])
        readme = self.projects / "nupkg/README.next-major-package.md"
        readme.write_text(f"# Du ABP {self.version}\n\n本地适配器。基于 {self.commit} 与清单 "
                          f"{self.options.input_sha256} 的工作树，源码嵌入符号，仅供本地研发，禁止分发。\n",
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
        pack.write(self.root / "manifest.json", dict(inputSha256=self.options.input_sha256,
                   exportSha256=pack.digest(self.root / "export.json"), packages={ADAPTER: item}))


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ("input", "base", "engine", "mirror", "output"):
        parser.add_argument("--" + name, type=Path, required=True)
    parser.add_argument("--input-sha256", required=True)
    options = parser.parse_args()
    try:
        plan = json.loads(checked(options.input, options.input_sha256))
        base = json.loads(checked(options.base, plan["baseSha256"]))
        engine = json.loads(checked(options.engine, plan["engineSha256"]))
        upstream = validate(plan, base, engine)
        verify_origin(plan)
        for name in EXTRA_TOOLS:
            checked(ROOT / name, plan["tools"][name])
        check_mirror(options.mirror, plan["archives"])
        options.branch, options.local_preflight, options.dotnet = plan["branch"], True, "dotnet"
        AdapterPack(options, plan, upstream).produce(upstream)
    except (OSError, KeyError, ValueError, subprocess.CalledProcessError) as error:
        print(error, file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
