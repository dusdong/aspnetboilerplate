"""从独立输入制备仅供本地验收的两个可选模块。"""
import argparse
import hashlib
import json
import os
from pathlib import Path
import shutil
import subprocess
from xml.etree import ElementTree as ET
from zipfile import ZipFile

ROOT = Path(__file__).resolve().parents[1]
BASE = "17724930b205d27ae6ef86a69da29a01635f2ceb"
BATCH = {"Du": "0.2.0-preview.obs1", "Original": "0.2.0-preview.obs1orig"}
MODULES = ("Abp.Serilog", "Abp.OpenTelemetry")


def digest(data):
    return hashlib.sha256(data).hexdigest()


def write(path, value):
    path.write_text(json.dumps(value, indent=2, sort_keys=True) + "\n")


def run(directory, *args):
    env = dict(os.environ, NUGET_PACKAGES=str(directory / "cache"),
               NUGET_HTTP_CACHE_PATH=str(directory / "http"))
    subprocess.run(["dotnet", *args], cwd=directory, env=env, check=True)


def inputs(directory, line):
    paths = ["Directory.Build.props", "global.json", "nupkg/TERMS.txt",
             "nupkg/Observability.targets", "nupkg/pack-observability.py"]
    for name in MODULES:
        paths.append(f"src/{name}/{name}.csproj")
        paths.extend(p.relative_to(ROOT) for p in (ROOT / "src" / name).glob("*.cs"))
    hashes = {}
    for path in paths:
        target = directory / path
        target.parent.mkdir(parents=True, exist_ok=True)
        shutil.copyfile(ROOT / path, target)
        hashes[str(path)] = digest(target.read_bytes())
    write(directory / "nupkg/inputs.json", dict(base=BASE, line=line, version=BATCH[line], sha256=hashes))


def inspect(directory, line, name, batch=BATCH):
    package = "Du." + name
    version = batch[line]
    stem = directory / "feed" / f"{package}.{version}"
    binary = Path(str(stem) + ".nupkg")
    symbols = Path(str(stem) + ".snupkg")
    with ZipFile(binary) as z, ZipFile(symbols) as s:
        meta = ET.fromstring(z.read(package + ".nuspec")).find("{*}metadata")
        for key, expected in (("id", package), ("version", version), ("license", "TERMS.txt")):
            if meta.findtext("{*}" + key) != expected:
                raise ValueError(key)
        for path in ("TERMS.txt", "inputs.json"):
            if z.read(path) != (directory / "nupkg" / path).read_bytes():
                raise ValueError(path)
        dll = f"lib/net10.0/{name}.dll"
        pdb = f"lib/net10.0/{name}.pdb"
        if [p for p in z.namelist() if p.endswith(".dll")] != [dll] or not s.read(pdb).startswith(b"BSJB"):
            raise ValueError(name)
        group = meta.find("{*}dependencies/{*}group")
        deps = {d.get("id"): d.get("version") for d in group}
        project = ET.parse(directory / f"src/{name}/{name}.csproj")
        expected = {d.get("Include"): d.get("Version") for d in project.findall(".//PackageReference")
                    if not d.get("Condition") or f"'{line}'" in d.get("Condition")}
        if group.get("targetFramework") != "net10.0" or deps != expected:
            raise ValueError((deps, expected))
        return dict(package=digest(binary.read_bytes()), symbols=digest(symbols.read_bytes()),
                    dll=digest(z.read(dll)), pdb=digest(s.read(pdb)), dependencies=deps)


def pack(directory, line, source):
    directory.mkdir(parents=True)
    inputs(directory, line)
    build_packages(directory, line, source, BATCH)


def servicing_flags(directory, version):
    """补丁模式交由统一的离线源映射还原，避免单源参数覆盖来源约束。"""
    return ["-p:ObservabilityLine=Du", "-p:Version=" + version, "-p:PathMap=" + str(directory) + "=/_",
            "-p:CustomAfterMicrosoftCommonTargets=" + str(directory / "nupkg/Observability.targets")]


def build_packages(directory, line, source, batch):
    manifest = {}
    for name in MODULES:
        flags = [f"src/{name}/{name}.csproj", "-p:ObservabilityLine=" + line,
                 "-p:Version=" + batch[line], "-p:PathMap=" + str(directory) + "=/_",
                 "-p:CustomAfterMicrosoftCommonTargets=" + str(directory / "nupkg/Observability.targets")]
        run(directory, "restore", *flags, "--source", source)
        run(directory, "pack", *flags, "-c", "Release", "--no-restore", "-o", "feed")
        manifest[name] = inspect(directory, line, name, batch)
    write(directory / "manifest.json", dict(line=line, version=batch[line], modules=manifest))


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("line", choices=BATCH)
    parser.add_argument("directory", type=Path)
    parser.add_argument("--source", required=True, type=Path, help="单一本机依赖镜像")
    args = parser.parse_args()
    pack(args.directory.resolve(), args.line, str(args.source.resolve(strict=True)))
