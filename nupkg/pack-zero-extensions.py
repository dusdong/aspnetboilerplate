#!/usr/bin/env python3
"""制备 Zero 的五个本地扩展包，保留独立构建目录和可复查的输入摘要。"""
import argparse
import hashlib
import io
import json
from pathlib import Path
import re
import shutil
import subprocess
import tarfile
import xml.etree.ElementTree as ET
from zipfile import ZipFile

LEGACY = "5ebc829677101c51bbac55f7b17aa5a957d00017"
CLASSIC = Path(__file__).resolve().parents[1]
# 顺序为构建顺序。同批包使用调用方指定的精确版本。
PACKAGES = {
    "Abp.Plastic.AutoMapper": ["Abp"],
    "Abp.Extension": ["Abp.Plastic.AutoMapper", "Abp.Zero.Common"],
    "Abp.Web.Extension": ["Abp.AspNetCore", "Abp.Extension"],
    "Abp.SqlSugar": ["Abp", "Abp.Extension"],
    "Abp.Infrastructure": ["Abp.AspNetCore", "Abp.EntityFrameworkCore", "Abp.Extension", "Abp.SqlSugar"],
}
BASE = {"Abp": "10.5.4", "Abp.Zero.Common": "10.5.4", "Abp.AspNetCore": "10.5.4",
        "Abp.EntityFrameworkCore": "10.5.1"}


def sha256(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def export_legacy(work, abpcore, *paths):
    archive = subprocess.check_output(["git", "-C", abpcore, "archive", LEGACY, "--", *paths])
    with tarfile.open(fileobj=io.BytesIO(archive)) as files:
        files.extractall(work / "legacy", filter="data")


def prepare(work, abpcore):
    # 只复制指定组件。源码树中的编译缓存、10.6 发行配置和其他产品均不参与。
    classic = work / "classic"
    for name in [*PACKAGES, "Abp.AutoMapper"]:
        if name != "Abp.Extension":
            shutil.copytree(CLASSIC / "src" / name, classic / "src" / name,
                            ignore=shutil.ignore_patterns("bin", "obj", ".DS_Store"))
    for name in ("Directory.Build.props", "global.json", "LICENSE.md", "nupkg/plastic-framework-extension.props"):
        (classic / name).parent.mkdir(parents=True, exist_ok=True)
        shutil.copyfile(CLASSIC / name, classic / name)
    shutil.copyfile(classic / "global.json", work / "global.json")

    export_legacy(work, abpcore, "Abp.Extension", "Directory.Build.props", "eng/PackageVersions.props",
                  "eng/FrameworkExtensionCandidate.props")
    return {str(p.relative_to(work)): sha256(p) for p in sorted(work.rglob("*")) if p.is_file()}


def write_config(path, feed):
    config = ET.Element("configuration")
    sources = ET.SubElement(config, "packageSources")
    ET.SubElement(sources, "clear")
    ET.SubElement(sources, "add", key="local", value=str(feed))
    ET.SubElement(sources, "add", key="nuget.org", value="https://api.nuget.org/v3/index.json")
    mapping = ET.SubElement(config, "packageSourceMapping")
    local = ET.SubElement(mapping, "packageSource", key="local")
    for name in PACKAGES:
        ET.SubElement(local, "package", pattern="Du." + name)
    ET.SubElement(ET.SubElement(mapping, "packageSource", key="nuget.org"), "package", pattern="*")
    ET.ElementTree(config).write(path, encoding="utf-8")


def verify(package, name, version, project, base=BASE, edges=None):
    dll = "Abp.AutoMapper" if name == "Abp.Plastic.AutoMapper" else name
    asset = "lib/net10.0/" + dll + ".dll"
    with ZipFile(package) as bundle:
        doc = ET.fromstring(bundle.read("Du." + name + ".nuspec")).find("{*}metadata")
        if (doc.findtext("{*}id"), doc.findtext("{*}version")) != ("Du." + name, version):
            raise ValueError(f"{name} 包标识或版本不符")
        dependencies = {node.get("id"): node.get("version") for node in doc.findall(".//{*}dependency")}
        internal = {key: value for key, value in dependencies.items()
                    if key.startswith(("Du.", "Abp.")) or key == "Abp"}
        expected = edges if edges is not None else {"Du." + key: "[" + base.get(key, version) + "]" for key in PACKAGES[name]}
        if internal != expected:
            raise ValueError(f"{name} 内部依赖不符 {internal}")
        if [f for f in bundle.namelist() if f.endswith(".dll")] != [asset] or any(
                f.endswith((".cs", ".pdb", ".config", ".json")) for f in bundle.namelist()):
            raise ValueError(f"{name} 存在不允许的资产或缺少 {asset}")
        if name == "Abp.Plastic.AutoMapper" and not {"LICENSE.md", "UPSTREAM.md"} <= set(bundle.namelist()):
            raise ValueError("产品适配器缺少许可或来源说明")
        dll_hash = hashlib.sha256(bundle.read(asset)).hexdigest()
        if dll_hash != sha256(project.parent / "bin" / "Release" / "net10.0" / (dll + ".dll")):
            raise ValueError(f"{name} 归档 DLL 与构建结果不一致")
    return {"file": package.name, "sha256": sha256(package), "asset": asset,
            "assetSha256": dll_hash, "dependencies": dependencies}


def test_packages(work, abpcore, receipt, classic=CLASSIC):
    version = receipt["version"]
    cache = work / "consumer-cache"
    options = ["-c", "Release", "-p:RestoreConfigFile=" + str(work / "NuGet.Config"),
               "-p:RestorePackagesPath=" + str(cache)]
    for name in ("FrameworkExtensions.PackageConsumer", "Zero.Settings.PackageConsumer"):
        directory = work / name
        shutil.copytree(classic / "test" / name, directory, ignore=shutil.ignore_patterns("bin", "obj"))
        subprocess.run(["dotnet", "run", "--project", directory, *options,
                        "-p:ExtensionVersion=" + version], cwd=work, check=True)
    consumer = work / "FrameworkExtensions.PackageConsumer"
    libraries = json.loads((consumer / "obj/project.assets.json").read_text(encoding="utf-8"))["libraries"]
    expected = {"Du." + name for name in (*PACKAGES, *BASE, "Abp.EntityFramework.Common", "Abp.Web.Common")}
    if ({key.split("/")[0] for key in libraries if key.startswith(("Du.", "Abp."))} != expected
            or any(node["type"] != "package" for node in libraries.values())):
        raise ValueError("五包消费图中存在意外的工程或框架依赖")
    for name, item in receipt["packages"].items():
        restored = cache / ("Du." + name).lower() / version.lower()
        metadata = json.loads((restored / ".nupkg.metadata").read_text(encoding="utf-8"))
        dll = consumer / "bin/Release/net10.0" / Path(item["asset"]).name
        if (Path(metadata["source"]).resolve() != work / "du"
                or sha256(restored / item["file"].lower()) != item["sha256"]
                or sha256(dll) != item["assetSha256"]):
            raise ValueError(f"{name} 还原来源、包或消费者程序集不匹配")

    # 在固定提交的临时导出中替换测试工程引用，原仓及原测试代码保持不变。
    tests = {"Abp.AutoMapper.Compatibility.Tests": "Du.Abp.Plastic.AutoMapper",
             "Abp.Extension.Hangfire.Tests": "Du.Abp.Extension"}
    export_legacy(work, abpcore, "eng/TestPackageVersions.props", "tests/Directory.Build.props",
                  *("tests/" + name for name in tests))
    for name, package in tests.items():
        path = work / "legacy/tests" / name / (name + ".csproj")
        project = ET.parse(path)
        reference = project.find(".//ProjectReference")
        reference.tag = "PackageReference"
        reference.attrib = {"Include": package, "Version": "[" + version + "]"}
        for target in project.iter("TargetFrameworks"):
            target.tag, target.text = "TargetFramework", "net10.0"
        project.write(path, encoding="utf-8")
        subprocess.run(["dotnet", "test", path, *options, "--logger", f"trx;LogFileName={name}.trx",
                        "--results-directory", work / "results"], cwd=work, check=True)
    receipt["consumerPackageCount"] = len(libraries)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--abpcore", type=Path, required=True, help="包含固定私有提交的本地 Git 仓")
    parser.add_argument("--artifacts", type=Path, required=True, help="新建的私有生产目录")
    parser.add_argument("--output", type=Path, required=True, help="本地候选包源")
    parser.add_argument("--version", required=True, help="五包统一版本，例如 0.2.0-preview.zero1")
    parser.add_argument("--test", action="store_true", help="先运行独立消费者和固定的映射、Hangfire 测试")
    args = parser.parse_args()
    version = args.version
    if not re.fullmatch(r"\d+\.\d+\.\d+-[A-Za-z0-9-]+(?:\.[A-Za-z0-9-]+)*", version):
        parser.error("请提供三段式本地预发行版本")
    work, output = args.artifacts.resolve(), args.output.resolve()
    work.mkdir(parents=True, mode=0o700)
    inputs = prepare(work, args.abpcore.resolve())
    feed = work / "du"
    feed.mkdir()
    config = work / "NuGet.Config"
    write_config(config, feed)
    receipt = {"version": version, "privateInput": LEGACY, "files": inputs,
               "sdk": subprocess.check_output(["dotnet", "--version"], cwd=work, text=True).strip(),
               "packages": {}}
    for name in PACKAGES:
        if name == "Abp.Extension":
            directory = work / "legacy" / name
            option = "-p:FrameworkExtensionLine=du"
        else:
            directory = work / "classic" / "src" / name
            option = "-p:PlasticFrameworkCandidate=true"
        project = directory / (name + ".csproj")
        subprocess.run(["dotnet", "pack", project, "-c", "Release", "-o", feed, option,
                        "-p:PackageVersion=" + version, "-p:GeneratePackageOnBuild=false",
                        "-p:RestoreConfigFile=" + str(config), "-p:RestorePackagesPath=" + str(work / "packages"),
                        "--nologo", "-v:q"], cwd=work, check=True)
        package = feed / ("Du." + name + "." + version + ".nupkg")
        item = verify(package, name, version, project)
        item["project"] = str(project.relative_to(work))
        receipt["packages"][name] = item
    if args.test:
        test_packages(work, args.abpcore.resolve(), receipt)
    (work / "receipt.json").write_text(json.dumps(receipt, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    output.mkdir(parents=True, exist_ok=True)
    for package in feed.glob("*.nupkg"):
        if (output / package.name).exists() and sha256(output / package.name) != sha256(package):
            raise FileExistsError(f"同名目标包内容不同，保留原件 {package.name}")
    for package in feed.glob("*.nupkg"):
        if not (output / package.name).exists():
            with (output / package.name).open("xb") as target:
                target.write(package.read_bytes())
    print(f"五个候选包已通过检查，输入和产物摘要见 {work / 'receipt.json'}")


if __name__ == "__main__":
    main()
