"""为 10.6 统一批次单独制备经典 HangFire 和 TestBase，本地验证专用。"""

import argparse
from hashlib import sha256
import json
from pathlib import Path
import re
import subprocess
import sys
from zipfile import ZipFile

from pack_base import PROJECTS, ROOT, TOOLS, check_mirror, pack, require, verify_origin
from pack_integrations import EXTRA_TOOLS, IntegrationPack, checked, export

SUPPORT = {"Abp.HangFire": {"Hangfire.Core": "1.8.24"}, "Abp.TestBase": {}}
TOOL_PATHS = TOOLS + EXTRA_TOOLS + ("nupkg/pack_test_support.py",)


def validate(plan, base):
    source = base["source"]
    require(source["mode"] == "local-base" and source["publicRelease"] is False and
            source["tfm"] == pack.TFM and source["sdk"] == pack.SDK and
            source["repository"] == pack.REPOSITORY and source["branch"] == plan["branch"] and
            source["version"] == base["version"] == base["packages"]["Du.Abp"]["version"] and
            re.fullmatch(r"10\.6\.0-preview\.1\.unified\.[0-9]{8}\.[1-9][0-9]*", base["version"]) and
            set(base["packages"]) == {"Du." + name for name in PROJECTS}, "基础批次不符")
    require(set(plan["tools"]) == set(TOOL_PATHS) and
            source["inputs"] == {k: plan["tools"][k] for k in TOOLS}, "工具不符")
    require(re.fullmatch(r"0\.2\.0-preview\.unified\.[0-9]{8}\.[1-9][0-9]*", plan["version"]),
            "测试组件版本不符")
    require(set(plan["projects"]) == {"Du." + n for n in SUPPORT}, "测试组件集合不符")
    external = set()
    for name, dependencies in SUPPORT.items():
        row = plan["projects"]["Du." + name]
        require(row["dependencies"] == {"Du.Abp": f"[{base['version']}]"} and row["external"] == dependencies,
                f"精确依赖不符 {name}")
        require(row["rootNamespace"] == "Abp" and row["assembly"] ==
                dict(name=name, version="10.5.1.0", culture="neutral", publicKeyToken=None),
                f"程序集或命名空间不符 {name}")
        external.update(row["assets"])
    require(external == plan["archives"].keys() and all(re.fullmatch(r"[\w.-]+/[\w.-]+", k)
            and not pack.framework_id(k.split("/")[0]) for k in external), "外部解析清单不符")


class TestSupportPack(IntegrationPack):
    def produce(self):
        # 基础批次的生产提交与本次交付分开核对，制包只需要其中的 Du.Abp。
        core = self.base["packages"]["Du.Abp"]
        upstream = self.options.base.parent / core["nupkg"]["path"]
        require(upstream.resolve().is_relative_to(self.options.base.parent) and
                upstream.name == f"Du.Abp.{core['version']}.nupkg", "基础包路径不符")
        copied = self.feed / upstream.name
        copied.write_bytes(checked(upstream, core["nupkg"]["sha256"]))
        with ZipFile(copied) as archive:
            require(sha256(archive.read("lib/net10.0/Abp.dll")).hexdigest() == core["dll"]["sha256"],
                    "基础 DLL 不符")

        files = export(self.projects, self.commit, tuple(SUPPORT))
        targets = "nupkg/integrations.targets"
        (self.projects / targets).write_bytes(checked(ROOT / targets, self.plan["tools"][targets]))
        (self.projects / "nupkg/README.next-major-package.md").write_text(
            f"# Du ABP {self.version}\n\n仅限本地测试，禁止分发。\n", encoding="utf-8")
        pack.write(self.root / "export.json", files)
        require(self.run("sdk", "--version").decode().strip() == pack.SDK, "SDK 版本不符")
        self.prepare_tool()
        self.extra_properties += ("-p:IntegrationBaseVersion=" + core["version"],
                                  "-p:CustomBeforeMicrosoftCommonTargets=" + str(self.projects / targets))
        products = {}
        for name in SUPPORT:
            identity = "Du." + name
            expected = self.plan["projects"][identity]
            item = self.pack(name, {"Du.Abp": core}, None)
            require(item["dependencies"] == expected["dependencies"] | expected["external"]
                    and item["inspection"]["assembly"] == expected["assembly"], f"实包契约漂移 {identity}")
            products[identity] = item

        checked(copied, core["nupkg"]["sha256"])
        copied.rename(self.output / copied.name)
        for kind, folder in (("nupkg", self.feed), ("snupkg", self.symbols)):
            require({p.name: pack.digest(p) for p in folder.iterdir()} ==
                    {item[kind]["name"]: item[kind]["sha256"] for item in products.values()}, f"{kind} 归档变化")
        verify_origin(self.plan)
        for path, digest in self.plan["tools"].items():
            checked(ROOT / path, digest)
        for path, digest in (files | {targets: self.plan["tools"][targets]}).items():
            checked(ROOT / path, digest)
            checked(self.projects / path, digest)
        pack.write(self.root / "manifest.json", dict(publicRelease=False, inputSha256=self.options.input_sha256,
                   commit=self.commit, version=self.version, baseSha256=self.plan["baseSha256"],
                   exportSha256=pack.digest(self.root / "export.json"), packages=products))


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
        for name in TOOL_PATHS:
            checked(ROOT / name, plan["tools"][name])
        check_mirror(options.mirror, plan["archives"])
        options.branch, options.local_preflight, options.dotnet = plan["branch"], True, "dotnet"
        TestSupportPack(options, plan, base).produce()
    except (OSError, KeyError, ValueError, subprocess.CalledProcessError) as error:
        print(error, file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
