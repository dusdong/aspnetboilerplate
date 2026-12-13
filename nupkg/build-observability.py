"""在独立还原目录中构建并运行可观测性安装组合，不制包。"""
import argparse
import json
import os
from pathlib import Path
import subprocess

ROOT = Path(__file__).resolve().parents[1]
VERSIONS = {"Source": "10.5.1", "Original": "10.5.0", "Du": "10.5.4"}
MODULES = {"Serilog", "OpenTelemetry"}


def verify(assets, line, modules, *, framework=None):
    graph = json.loads(assets.read_text())
    prefix = "Du." if line == "Du" else ""
    expected = {prefix + "Abp": (framework or VERSIONS[line])}
    if "Serilog" in modules:
        expected[prefix + "Abp.AspNetCore"] = (framework or VERSIONS[line])
        expected[prefix + "Abp.Web.Common"] = "10.5.1" if line == "Du" and not framework else (framework or VERSIONS[line])
    packages = {}
    projects = set()
    for key, entry in graph["targets"]["net10.0"].items():
        name, version = key.split("/")
        if entry["type"] == "project":
            projects.add(name)
        elif name in ("Abp", "Du.Abp") or name.startswith(("Abp.", "Du.Abp.")):
            packages[name] = version
    if packages != expected or projects != {"Du.Abp." + module for module in modules}:
        raise ValueError(f"{line} 还原图不匹配 {projects} {packages}")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("line", choices=VERSIONS)
    parser.add_argument("modules", choices=[*sorted(MODULES), "Both"])
    parser.add_argument("directory", type=Path, help="新的专用目录")
    parser.add_argument("--source", default="https://api.nuget.org/v3/index.json", help="单一公共源或本机公开包镜像")
    args = parser.parse_args()
    modules = MODULES if args.modules == "Both" else {args.modules}
    work = args.directory.resolve()
    work.mkdir(parents=True)
    env = dict(os.environ, NUGET_PACKAGES=str(work / "packages"), NUGET_HTTP_CACHE_PATH=str(work / "http"))
    project = ROOT / "test/Observability.Tests/Observability.Tests.csproj"
    flags = [project, "--artifacts-path", work, "-p:ObservabilityLine=" + args.line, "-p:Modules=" + args.modules]

    def run(*command):
        subprocess.run(["dotnet", *command], cwd=ROOT, env=env, check=True)

    run("restore", *flags, "--source", args.source)
    verify(work / "obj/Observability.Tests/project.assets.json", args.line, modules)
    run("build", *flags, "--no-restore", "-c", "Release")
    run(work / "bin/Observability.Tests/release/Observability.Tests.dll")


if __name__ == "__main__":
    main()
