"""使用已冻结的十件基础包在本地制备八件集成和两件观测，禁止分发。"""

import argparse
from hashlib import sha256
import importlib.util
import json
from pathlib import Path
import re
import shutil
import subprocess
import sys
from xml.etree import ElementTree as ET
from zipfile import ZipFile

from pack_base import BasePack, PROJECTS, TOOLS, ROOT, check_mirror, pack, require, verify_origin

INTEGRATIONS = ("Abp.ZeroCore.OpenIddict", "Abp.ZeroCore.OpenIddict.EntityFrameworkCore",
                "Abp.AspNetCore.OpenIddict", "Abp.MailKit", "Abp.Zero.Ldap",
                "Abp.HangFire.AspNetCore", "Abp.RedisCache", "Abp.HtmlSanitizer")
OBSERVABILITY = ("Abp.Serilog", "Abp.OpenTelemetry")
EXTRA_TOOLS = ("nupkg/pack_integrations.py", "nupkg/integrations.targets")


def checked(path, digest):
    data = path.read_bytes()
    require(path.is_absolute() and path.resolve() == path and sha256(data).hexdigest() == digest,
            f"路径或摘要不符 {path}")
    return data


def validate(plan, base):
    source = base["source"]
    require(source["mode"] == "local-base" and source["publicRelease"] is False and
            source["tfm"] == pack.TFM and source["sdk"] == pack.SDK and
            all(source[k] == plan[k] for k in ("commit", "tree", "branch")) and
            source["version"] == base["version"] and
            re.fullmatch(r"10\.6\.0-preview\.1\.unified\.[0-9]{8}\.[1-9][0-9]*", base["version"]),
            "基础批次不符")
    require(set(plan["tools"]) == set(TOOLS + EXTRA_TOOLS) and
            source["inputs"] == {k: plan["tools"][k] for k in TOOLS}, "上游工具不符")
    require(set(base["packages"]) == {"Du." + n for n in PROJECTS}, "基础包集合不符")
    require(re.fullmatch(r"0\.2\.0-preview\.unified\.[0-9]{8}\.[1-9][0-9]*", plan["version"]),
            "集成包版本不符")
    require(set(plan["projects"]) == {"Du." + n for n in INTEGRATIONS + OBSERVABILITY}, "集成或观测集合不符")
    available = dict.fromkeys(base["packages"], "[" + base["version"] + "]")
    external = set()
    for n, row in base["packages"].items():
        require(row["version"] == base["version"] and all(k in available and available[k] == v
                for k, v in row["dependencies"].items() if pack.framework_id(k)), f"基础依赖不符 {n}")
    for name in INTEGRATIONS + OBSERVABILITY:
        row = plan["projects"]["Du." + name]
        require(row["dependencies"] and all(k in available and available[k] == v for k, v in row["dependencies"].items()),
                f"精确内部边或顺序不符 {name}")
        require(not any(pack.framework_id(k) for k in row["external"]), f"外部声明含框架 {name}")
        external.update(row["assets"])
        available["Du." + name] = "[" + plan["version"] + "]"
    require(external == plan["archives"].keys() and all(re.fullmatch(r"[\w.-]+/[\w.-]+", k)
            and not pack.framework_id(k.split("/")[0]) for k in external), "外部解析清单不符")


def export(folder, commit, names):
    # 只在独立加载的导出器内选择源码目录，保留基础入口的原表和逐 blob 检查。
    spec = importlib.util.spec_from_file_location("integration_export", ROOT / "nupkg/pack_base.py")
    exporter = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(exporter)
    exporter.PROJECTS = names
    if names == OBSERVABILITY:
        exporter.INPUTS = tuple(p for p in exporter.INPUTS if p not in
                                ("common.props", "configureawait.props", "LICENSE.md")) + ("nupkg/TERMS.txt",)
    return exporter.export_source(folder, commit)


class IntegrationPack(BasePack):
    def __init__(self, options, plan, base):
        super().__init__(options, {**plan, "projects": {n: {"dependencies": {
            k: v for k, v in row["dependencies"].items() if pack.framework_id(k)}}
            for n, row in base["packages"].items()}})
        self.plan = plan
        self.base = base
        config = ET.parse(self.config)
        mapping = config.find("./packageSourceMapping/packageSource[@key='base']")
        for n, row in base["packages"].items():
            self.versions[n] = self.packages[n]["version"] = row["version"]
        for n, row in plan["projects"].items():
            ET.SubElement(mapping, "package", pattern=n)
            self.packages[n] = dict(version=self.version, sourceProject=f"src/{n[3:]}/{n[3:]}.csproj",
                                    dependencies=row["dependencies"], target=pack.TFM, source="next-major-local")
            self.versions[n] = self.version
        config.write(self.config, encoding="utf-8")

    def evaluate(self, name, project, label, properties):
        result = super().evaluate(name, project, label, properties)
        values = result["Properties"]
        require(values["RootNamespace"] == self.plan["projects"]["Du." + name]["rootNamespace"],
                f"根命名空间漂移 {name}")
        if label == "normal-evaluation" and name in OBSERVABILITY:
            # 普通观测工程已带 Du 前缀，先验证其原始值，再按共用检查器的程序集命名规则核对。
            require(values["PackageId"] == "Du." + name, f"普通观测身份漂移 {name}")
            values["PackageId"] = values["PackageId"].removeprefix("Du.")
        return result

    def produce(self):
        products = {}
        for n, row in self.base["packages"].items():
            asset = row["nupkg"]
            path = self.options.base.parent / asset["path"]
            require(path.resolve().is_relative_to(self.options.base.parent) and
                    path.name == f"{n}.{row['version']}.nupkg", f"上游路径不符 {n}")
            target = self.feed / path.name
            target.write_bytes(checked(path, asset["sha256"]))
            with ZipFile(target) as archive:
                dll = row["dll"]
                require(dll["path"] == f"lib/net10.0/{n[3:]}.dll" and
                        sha256(archive.read(dll["path"])).hexdigest() == dll["sha256"], f"上游 DLL 不符 {n}")
            products[n] = row
        require(self.run("sdk", "--version").decode().strip() == pack.SDK, "SDK 版本不符")
        self.prepare_tool()
        common = (*self.extra_properties, "-p:IntegrationBaseVersion=" + self.base["version"])
        for group, names in (("observability", OBSERVABILITY), ("integrations", INTEGRATIONS)):
            self.projects = self.root / group
            files = export(self.projects, self.commit, names)
            tools = self.projects / "nupkg"
            props = tools / "integrations.targets"
            props.write_bytes(checked(ROOT / EXTRA_TOOLS[1], self.plan["tools"][EXTRA_TOOLS[1]]))
            self.extra_properties = (*common, "-p:CustomBeforeMicrosoftCommonTargets=" + str(props))
            if names == OBSERVABILITY:
                # 文档文件名在公共 targets 导入前已求值，需要提前显式打开。
                self.extra_properties += ("-p:ObservabilityLine=Du", "-p:GenerateDocumentationFile=true")
                shutil.copyfile(tools / "TERMS.txt", self.projects / "LICENSE.md")
                pack.write(tools / "inputs.json", dict(commit=self.commit, files=files,
                           inputSha256=self.options.input_sha256, version=self.version))
            (tools / "README.next-major-package.md").write_text(
                f"# Du ABP {self.version}\n\n仅限本地验收，禁止分发。\n", encoding="utf-8")
            pack.write(self.root / (group + ".json"), files)
            for name in names:
                n = "Du." + name
                expected = self.plan["projects"][n]
                item = self.pack(name, products, None)
                require(item["dependencies"] == expected["dependencies"] | expected["external"]
                        and item["inspection"]["assembly"] == expected["assembly"], f"依赖或程序集身份漂移 {n}")
                if names == OBSERVABILITY:
                    with ZipFile(self.feed / item["nupkg"]["name"]) as archive:
                        require(archive.read("TERMS.txt") == (tools / "TERMS.txt").read_bytes()
                                and archive.read("inputs.json") == (tools / "inputs.json").read_bytes(),
                                f"观测声明或输入记录漂移 {n}")
                products[n] = item
            for name, digest in files.items():
                checked(ROOT / name, digest)
                checked(self.projects / name, digest)
        upstream = self.output / "upstream"
        upstream.mkdir()
        for n in self.base["packages"]:
            path = self.feed / Path(products.pop(n)["nupkg"]["path"]).name
            path.rename(upstream / path.name)
        for field, folder in (("nupkg", self.feed), ("snupkg", self.symbols)):
            require({p.name: pack.digest(p) for p in folder.iterdir()} ==
                    {item[field]["name"]: item[field]["sha256"] for item in products.values()}, f"{field} 归档变化")
        verify_origin(self.plan)
        for name in EXTRA_TOOLS:
            checked(ROOT / name, self.plan["tools"][name])
        pack.write(self.root / "manifest.json", dict(inputSha256=self.options.input_sha256, packages=products))


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ("input", "base", "mirror", "output"):
        parser.add_argument("--" + name, type=Path, required=True)
    parser.add_argument("--input-sha256", required=True)
    options = parser.parse_args()
    try:
        plan = json.loads(checked(options.input, options.input_sha256))
        base = json.loads(checked(options.base, plan["baseSha256"]))
        validate(plan, base)
        verify_origin(plan)
        for name in EXTRA_TOOLS:
            checked(ROOT / name, plan["tools"][name])
        check_mirror(options.mirror, plan["archives"])
        options.branch, options.local_preflight, options.dotnet = plan["branch"], True, "dotnet"
        IntegrationPack(options, plan, base).produce()
    except (OSError, KeyError, ValueError, subprocess.CalledProcessError) as error:
        print(error, file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
