"""从两个固定 Git 对象在新目录制备本机 Zero 10.6 试用包。"""
import argparse
import difflib
import importlib.util
import io
import json
from pathlib import Path
import re
import shutil
import subprocess
import sys
import tarfile
import xml.etree.ElementTree as ET
from zipfile import ZipFile


def tool(name):
    spec = importlib.util.spec_from_file_location(name, Path(__file__).with_name(name + ".py"))
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


ext = tool("pack-zero-extensions")
integ = tool("pack-zero-integrations")
obs = tool("pack-observability")
build = tool("build-observability")
consume = tool("verify-observability")
SOURCE = "d557e85701b4570b96ac25cd262fb4a79ea5beb9"
FRAMEWORK = "10.6.0-preview.1"
BASE = dict.fromkeys(set(integ.BASE) | set(ext.BASE), FRAMEWORK)
MODULES = (*integ.MODULES, *ext.PACKAGES, *obs.MODULES)
sha = ext.sha256
SIGNED = {
    "Du.Abp.10.6.0-preview.1.nupkg": "0fe2ec10981f7bb136abb2d21ee14a4a85d880be9fabf74e16ad1b2afe21e605",
    "Du.Abp.AspNetCore.10.6.0-preview.1.nupkg": "b434b8879c60c67d59b61c322bd8ede3359d78b3776707ca1abd1d0df843aca3",
    "Du.Abp.AspNetCore.SignalR.10.6.0-preview.1.nupkg": "286b585745b722ba662495b7722c76ff24245ff93ac5780767f86f79328d394e",
    "Du.Abp.Castle.Log4Net.10.6.0-preview.1.nupkg": "250047a33dc2c4b54f7c41b626ad4e6845c53ac670182d28f222edeb4a5417fb",
    "Du.Abp.EntityFramework.Common.10.6.0-preview.1.nupkg": "5f1a55c117e61491f2672a4364e84f9a4389fb45d3f6b0f143780ee5cd10299d",
    "Du.Abp.EntityFrameworkCore.10.6.0-preview.1.nupkg": "9a0f2ef89b5651dceef848dfc4b86c77a0b478555b0187c78bc30288e87afe94",
    "Du.Abp.Web.Common.10.6.0-preview.1.nupkg": "896a54d4aa85d03ef3204cbd4b88cc812a36caa2191bffc51cca845cd75fd642",
    "Du.Abp.Zero.Common.10.6.0-preview.1.nupkg": "8a24b866458142baa0c52c6ed50fce1973174279c12642884ac349a9350428f0",
    "Du.Abp.ZeroCore.10.6.0-preview.1.nupkg": "a027931aa62ff62017bdbc6c7d795a9ffd0dc76eede55cd57c746eff89fd80aa",
    "Du.Abp.ZeroCore.EntityFrameworkCore.10.6.0-preview.1.nupkg": "8ef4340a014fb1eb3213e4d8848315e521014d6a7634a874344d72dd6a870f54",
}


def mirror_check(source):
    # 只允许平铺的普通包，杜绝用第三方文件名伪装其他框架包。
    found = {}
    for path in source.iterdir():
        if path.is_symlink() or not path.is_file() or path.suffix != ".nupkg":
            raise ValueError(path)
        with ZipFile(path) as z:
            spec, = [p for p in z.namelist() if p.endswith(".nuspec")]
            name = ET.fromstring(z.read(spec)).findtext("{*}metadata/{*}id").lower()
        if name.startswith(("du.", "abp.")) or name == "abp":
            found[path.name] = sha(path)
    if found != SIGNED:
        raise ValueError("本机镜像与签后框架清单不符")


def hashes(root):
    return {str(p.relative_to(root)): sha(p) for p in sorted(root.rglob("*")) if p.is_file()}


def replace_edge(path, name, old):
    data = path.read_bytes()
    if name == "Abp.Zero.Common" and sha(path) != "c56a943a564a17c42fa3af6bb78d555563d63d4866cc05e867cd20a4c5ba160b":
        raise ValueError("私仓构建属性偏离固定对象")
    match = f'<PackageReference Include="Du.{name}" Version="[{old}]"'.encode()
    if data.count(match) != 1:
        raise ValueError(f"{path.name} 预期唯一精确边 {name}")
    path.write_bytes(data.replace(match, match.replace(old.encode(), FRAMEWORK.encode())))


def prepare(work, abpcore, version):
    classic = work / "classic"
    paths = ["common.props", "configureawait.props", "LICENSE.md", "Directory.Build.props",
             "global.json", "nupkg/abp_nupkg.png", "nupkg/plastic-framework-extension.props",
             "nupkg/TERMS.txt", "nupkg/Observability.targets", "test/Observability.Tests",
             "test/FrameworkExtensions.PackageConsumer", "test/Zero.Settings.PackageConsumer",
             "src/Abp.AutoMapper", *("src/" + n for n in MODULES if n != "Abp.Extension")]
    data = subprocess.check_output(["git", "-C", ext.CLASSIC, "archive", SOURCE, "--", *paths])
    with tarfile.open(fileobj=io.BytesIO(data)) as archive:
        archive.extractall(classic, filter="data")
    ext.export_legacy(work, abpcore, "Abp.Extension", "Directory.Build.props", "eng/PackageVersions.props",
                      "eng/FrameworkExtensionCandidate.props")
    before = hashes(work)
    originals = {p: (work / p).read_bytes() for p in before if p.endswith((".csproj", ".props"))}
    expected = {}
    for name in MODULES:
        project = classic / "src" / name / (name + ".csproj")
        if name in integ.MODULES:
            expected[name] = integ.prepare(project, BASE | dict.fromkeys(integ.MODULES, version))
        elif name == "Abp.Extension":
            replace_edge(work / "legacy/eng/FrameworkExtensionCandidate.props", "Abp.Zero.Common", "10.5.4")
        else:
            edges = {"Abp.Serilog": ["Abp.AspNetCore"], "Abp.OpenTelemetry": ["Abp"]}
            for edge in (ext.PACKAGES | edges)[name]:
                if edge in BASE:
                    replace_edge(project, edge, "10.5.1" if edge == "Abp.EntityFrameworkCore" else "10.5.4")
    after = hashes(work)
    changes = [p for p in before if before[p] != after[p]]
    if len(changes) != len(MODULES):
        raise ValueError(changes)
    (work / "inputs.diff").write_text("".join(
        line for p in changes for line in difflib.unified_diff(
            originals[p].decode().splitlines(True), (work / p).read_text().splitlines(True), p, p)))
    tools = {p.name: sha(p) for p in [Path(__file__), *(Path(m.__file__) for m in (ext, integ, obs, build, consume))]}
    inputs = dict(base=SOURCE, privateInput=ext.LEGACY, version=version, line="Du",
                  before=before, sha256=after, tools=tools, signed=SIGNED)
    obs.write(work / "inputs.json", inputs)
    shutil.copyfile(classic / "global.json", work / "global.json")
    return expected


def configure(work, source):
    ext.write_config(work / "NuGet.Config", work / "du")
    config = ET.parse(work / "NuGet.Config")
    sources = config.findall("packageSources/add")
    sources[1].set("key", "mirror")
    sources[1].set("value", str(source))
    local, mirror = config.findall("packageSourceMapping/packageSource")
    for name in (*integ.MODULES, *obs.MODULES):
        ET.SubElement(local, "package", pattern="Du." + name)
    mirror.set("key", "mirror")
    ET.SubElement(mirror, "package", pattern="Du.*")
    # 第三方还原使用官方源，观测制包的 --source 单独限制为镜像。
    mirror.remove(mirror.find("package"))
    ET.SubElement(config.find("packageSources"), "add", key="official", value="https://api.nuget.org/v3/index.json")
    official = ET.SubElement(config.find("packageSourceMapping"), "packageSource", key="official")
    ET.SubElement(official, "package", pattern="*")
    config.write(work / "NuGet.Config")


def pack(work, version, expected):
    feed = work / "du"
    feed.mkdir()
    items = {}
    for name in (*integ.MODULES, *ext.PACKAGES):
        directory = work / "classic/src" / name
        flags = []
        if name == "Abp.Extension":
            directory = work / "legacy" / name
            flags.append("-p:FrameworkExtensionLine=du")
        elif name in ext.PACKAGES:
            flags.append("-p:PlasticFrameworkCandidate=true")
        else:
            flags.extend(["-p:RepositoryCommit=" + SOURCE,
                          "-p:RepositoryUrl=https://github.com/dusdong/aspnetboilerplate"])
        project = directory / (name + ".csproj")
        print("制包", name, flush=True)
        subprocess.run(["dotnet", "pack", project, "-c", "Release", "-o", feed, *flags,
                        "-p:PackageVersion=" + version, "-p:GeneratePackageOnBuild=false",
                        "-p:RestoreConfigFile=" + str(work / "NuGet.Config"), "--nologo"], cwd=work, check=True)
        package = feed / f"Du.{name}.{version}.nupkg"
        items[name] = ext.verify(package, name, version, project, BASE, expected.get(name))
    return items


def observations(work, source, version):
    classic = work / "classic"
    directory = work / "observations"
    inputs = json.loads((work / "inputs.json").read_text())
    paths = {"Directory.Build.props", "global.json", "nupkg/TERMS.txt", "nupkg/Observability.targets"}
    for name in obs.MODULES:
        paths.add(f"src/{name}/{name}.csproj")
        paths.update(str(p.relative_to(classic)) for p in (classic / "src" / name).glob("*.cs"))
    for path in paths:
        target = directory / path
        target.parent.mkdir(parents=True, exist_ok=True)
        shutil.copyfile(classic / path, target)
    for key in ("before", "sha256"):
        inputs[key] = {p: inputs[key]["classic/" + p] for p in paths}
    if hashes(directory) != inputs["sha256"]:
        raise ValueError("观测输入不符")
    obs.write(directory / "nupkg/inputs.json", inputs)
    obs.build_packages(directory, "Du", source, {"Du": version})
    lock = json.loads((directory / "manifest.json").read_text())
    items = {}
    for name, item in lock["modules"].items():
        package = directory / "feed" / f"Du.{name}.{version}.nupkg"
        dll = f"lib/net10.0/{name}.dll"
        if item["dll"] != sha(directory / f"src/{name}/bin/Release/net10.0/{name}.dll"):
            raise ValueError(name)
        items[name] = dict(file=package.name, sha256=item["package"], asset=dll,
                           assetSha256=item["dll"], dependencies=item["dependencies"])
        shutil.copyfile(package, work / "du" / package.name)
    return items


def verify_feed(feed, receipt):
    items = receipt["packages"]
    if set(items) != set(MODULES) or set(feed.iterdir()) != {feed / i["file"] for i in items.values()}:
        raise ValueError("十五包清单不符")
    for name, item in items.items():
        path = feed / f'Du.{name}.{receipt["version"]}.nupkg'
        if path.name != item["file"] or sha(path) != item["sha256"]:
            raise ValueError(name)
        with ZipFile(path) as z:
            files = z.namelist()
            if (len(files) != len(set(files)) or
                    [p for p in files if p.endswith(".dll")] != [item["asset"]] or
                    obs.digest(z.read(item["asset"])) != item["assetSha256"] or
                    any(p.startswith("lib/") and not p.startswith("lib/net10.0/") for p in files)):
                raise ValueError(name)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--source", required=True, type=Path)
    parser.add_argument("--abpcore", required=True, type=Path)
    parser.add_argument("--artifacts", required=True, type=Path)
    parser.add_argument("--version", required=True)
    parser.add_argument("--servicing-input", type=Path, help="独立的本地服务补丁输入")
    parser.add_argument("--input-sha256", help="从外部核准的服务补丁输入摘要")
    args = parser.parse_args()
    if args.servicing_input or args.input_sha256:
        if not (args.servicing_input and args.input_sha256):
            parser.error("补丁模式须同时指定输入与摘要")
        return tool("zero_servicing").run(args, sys.modules[__name__])
    version = args.version
    if not re.fullmatch(r"0\.2\.0-preview\.z106\.[1-9][0-9]*", version):
        parser.error("只接受独立的 z106 批次")
    source, work, abpcore = args.source.resolve(), args.artifacts.resolve(), args.abpcore.resolve()
    mirror_check(source)
    work.mkdir(parents=True, mode=0o700)
    expected = prepare(work, abpcore, version)
    sdk = subprocess.check_output(["dotnet", "--version"], cwd=work, text=True).strip()
    if sdk != "10.0.405":
        raise ValueError(sdk)
    configure(work, source)
    items = pack(work, version, expected)
    receipt = dict(version=version, sdk=sdk, packages=items, inputs=sha(work / "inputs.json"))
    ext.test_packages(work, abpcore, dict(version=version, packages={k: items[k] for k in ext.PACKAGES}),
                      work / "classic")
    # 单源还原不能继承十三包的源映射。
    (work / "NuGet.Config").rename(work / "production.config")
    mirror_check(source)
    items.update(observations(work, source, version))
    classic = work / "classic"
    for choice in ("OpenTelemetry", "Serilog", "Both"):
        project = classic / "test/Observability.Tests/Observability.Tests.csproj"
        out = work / ("source-" + choice)
        out.mkdir()
        flags = [project, "--artifacts-path", out, "-p:ObservabilityLine=Du", "-p:Modules=" + choice]
        obs.run(out, "restore", *flags, "--source", source)
        build.verify(out / "obj/Observability.Tests/project.assets.json", "Du",
                     build.MODULES if choice == "Both" else {choice}, framework=FRAMEWORK)
        obs.run(out, "build", *flags, "--no-restore", "-c", "Release")
        obs.run(out, out / "bin/Observability.Tests/release/Observability.Tests.dll")
        consume.consume(work / ("package-" + choice), work / "observations", source, choice,
                        framework=FRAMEWORK, root=classic)
    verify_feed(work / "du", receipt)
    obs.write(work / "receipt.json", receipt)


if __name__ == "__main__":
    main()
