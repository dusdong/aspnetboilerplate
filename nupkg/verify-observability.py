"""从真实包独立还原、编译和运行一组安装组合。"""
import argparse
import hashlib
import json
import os
from pathlib import Path
import shutil
import subprocess
from xml.etree import ElementTree as ET

ROOT = Path(__file__).resolve().parents[1]
MODULES = ("Abp.Serilog", "Abp.OpenTelemetry")


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def verify_graph(graph, expected):
    actual = {}
    for key, item in graph.items():
        name, version = key.split("/")
        if item["type"] == "project" and name != "Observability.Tests":
            raise ValueError(key)
        if name in ("Abp", "Du.Abp") or name.startswith(("Abp.", "Du.Abp.")):
            actual[name] = version
    if actual != expected:
        raise ValueError((actual, expected))


def consume(work, batch, source, selection, *, framework=None, root=ROOT):
    lock = json.loads((batch / "manifest.json").read_text())
    version = lock["version"]
    du = lock["line"] == "Du"
    prefix, core = ("Du.", framework or "10.5.4") if du else ("", "10.5.0")
    expected = {prefix + "Abp": core}
    modules = MODULES if selection == "Both" else ("Abp." + selection,)
    if "Abp.Serilog" in modules:
        expected[prefix + "Abp.AspNetCore"] = core
        expected[prefix + "Abp.Web.Common"] = "10.5.1" if du and not framework else core
    work.mkdir(parents=True)
    tests = root / "test/Observability.Tests"
    for file in [root / "global.json", Path(__file__).with_name("LoadedModules.cs"), *tests.glob("*.cs")]:
        shutil.copyfile(file, work / file.name)
    project = ET.parse(tests / "Observability.Tests.csproj")
    group = project.find("ItemGroup")
    for ref in group.findall("ProjectReference"):
        group.remove(ref)
    for name in modules:
        package = "Du." + name
        expected[package] = version
        ET.SubElement(group, "PackageReference", Include=package, Version=f"[{version}]")
    project.write(work / "Observability.Tests.csproj")
    env = dict(os.environ, NUGET_PACKAGES=str(work / "cache"), NUGET_HTTP_CACHE_PATH=str(work / "http"))

    def run(*args):
        subprocess.run(["dotnet", *args], cwd=work, env=env, check=True)

    flag = "-p:Modules=" + selection
    run("restore", flag, "--source", source, "--source", batch / "feed")
    graph = json.loads((work / "obj/project.assets.json").read_text())["targets"]["net10.0"]
    verify_graph(graph, expected)
    for name in modules:
        stem = f"Du.{name}.{version}".lower()
        path = work / "cache" / ("du." + name.lower()) / version
        if (sha(path / (stem + ".nupkg")) != lock["modules"][name]["package"] or
                json.loads((path / ".nupkg.metadata").read_text())["source"] != str(batch / "feed")):
            raise ValueError("包来源或内容不符 " + name)
    run("build", flag, "-c", "Release", "--no-restore")
    output = work / "bin/Release/net10.0"
    deps = json.loads((output / "Observability.Tests.deps.json").read_text())
    verify_graph(deps["libraries"], expected)
    run(output / "Observability.Tests.dll")
    loaded = json.loads((work / "loaded.json").read_text())
    if loaded != {name: lock["modules"][name]["dll"] for name in modules}:
        raise ValueError(loaded)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("batch", type=Path)
    parser.add_argument("selection", choices=["Both", "OpenTelemetry", "Serilog"])
    parser.add_argument("directory", type=Path)
    parser.add_argument("--source", required=True, type=Path)
    args = parser.parse_args()
    consume(args.directory.resolve(), args.batch.resolve(), args.source.resolve(strict=True), args.selection)
