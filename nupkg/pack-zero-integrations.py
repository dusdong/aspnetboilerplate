#!/usr/bin/env python3
"""从 Du 10.5.4 的固定源码生成 Zero 所需的八个本地经典集成候选。"""
import argparse
import io
from pathlib import Path
import shutil
import subprocess
import tarfile
import tempfile
import xml.etree.ElementTree as ET
import zipfile

SOURCE = "4ee958b9747dbff17030aa470a15750d5b513d2c"
VERSION = "0.1.0-preview.2"
MODULES = (
    "Abp.ZeroCore.OpenIddict", "Abp.ZeroCore.OpenIddict.EntityFrameworkCore",
    "Abp.AspNetCore.OpenIddict", "Abp.MailKit", "Abp.Zero.Ldap",
    "Abp.HangFire.AspNetCore", "Abp.RedisCache", "Abp.HtmlSanitizer",
)
BASE = {name: "10.5.4" for name in (
    "Abp", "Abp.ZeroCore", "Abp.Zero.Common", "Abp.ZeroCore.EntityFrameworkCore", "Abp.AspNetCore"
)}
DEPENDENCIES = {**BASE, **dict.fromkeys(MODULES, VERSION)}


def prepare(project, dependencies=DEPENDENCIES):
    tree = ET.parse(project)
    tree.find(".//PackageId").text = "Du." + project.stem
    expected = {}
    for ref in tree.iter("ProjectReference"):
        source = Path(ref.attrib["Include"].replace("\\", "/")).stem
        package = "Du." + source
        version = "[" + dependencies[source] + "]"
        ref.tag = "PackageReference"
        ref.attrib.update(Include=package, Version=version)
        expected[package] = version
    tree.write(project, encoding="utf-8", xml_declaration=True)
    return expected


def verify(archive, name, expected):
    with zipfile.ZipFile(archive) as bundle:
        document = ET.fromstring(bundle.read("Du." + name + ".nuspec"))
        metadata = document.find("{*}metadata")
        if (metadata.findtext("{*}id"), metadata.findtext("{*}version")) != ("Du." + name, VERSION):
            raise ValueError(f"{name} 包身份不匹配")
        if "lib/net9.0/" + name + ".dll" not in bundle.namelist():
            raise ValueError(f"{name} 缺少源工程程序集")
        dependencies = {d.get("id"): d.get("version") for d in metadata.findall(".//{*}dependency")
                        if d.get("id").startswith(("Abp.", "Du.Abp")) or d.get("id") == "Abp"}
        if dependencies != expected:
            raise ValueError(f"{name} 内层依赖与固定清单不符：{dependencies}")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output", type=Path, required=True)
    output = parser.parse_args().output.resolve()
    output.mkdir(parents=True, exist_ok=True)
    repo = Path(__file__).resolve().parents[1]
    files = ["common.props", "configureawait.props", "LICENSE.md", "nupkg/abp_nupkg.png",
             "Directory.Build.props", "global.json", *("src/" + name for name in MODULES)]
    archive = subprocess.check_output(["git", "archive", SOURCE, "--", *files], cwd=repo)
    with tempfile.TemporaryDirectory(prefix="du-zero-classic-") as tmp:
        work = Path(tmp)
        with tarfile.open(fileobj=io.BytesIO(archive)) as source:
            source.extractall(work, filter="data")
        # 只有本批八个 ID 从本地产物读取，基础包和第三方包从公共源还原。
        feed = work / "feed"
        feed.mkdir()
        config = ET.Element("configuration")
        sources = ET.SubElement(config, "packageSources")
        ET.SubElement(sources, "clear")
        ET.SubElement(sources, "add", key="local", value=str(feed))
        ET.SubElement(sources, "add", key="public", value="https://api.nuget.org/v3/index.json")
        mapping = ET.SubElement(config, "packageSourceMapping")
        local = ET.SubElement(mapping, "packageSource", key="local")
        for name in MODULES:
            ET.SubElement(local, "package", pattern="Du." + name)
        ET.SubElement(ET.SubElement(mapping, "packageSource", key="public"), "package", pattern="*")
        ET.ElementTree(config).write(work / "NuGet.Config", encoding="utf-8")
        for name in MODULES:
            project = work / "src" / name / (name + ".csproj")
            expected = prepare(project)
            subprocess.run(["dotnet", "pack", str(project), "-c", "Release", "-o", str(feed),
                            "-p:PackageVersion=" + VERSION, "-p:RepositoryCommit=" + SOURCE,
                            "-p:RepositoryUrl=https://github.com/dusdong/aspnetboilerplate",
                            "-p:RestorePackagesPath=" + str(work / "packages"),
                            "-p:GeneratePackageOnBuild=false", "--nologo", "-v:q"], cwd=work, check=True)
            verify(feed / ("Du." + name + "." + VERSION + ".nupkg"), name, expected)
        for package in feed.glob("*.nupkg"):
            target = output / package.name
            if target.exists() and package.read_bytes() != target.read_bytes():
                raise FileExistsError(f"目标已有不同内容的同版候选：{target.name}")
        for package in feed.glob("*.nupkg"):
            shutil.copy2(package, output / package.name)


if __name__ == "__main__":
    main()
