"""离线核对已冻结的 Zero 批次，不从当前工作树生产历史包。"""

import argparse
import json
from pathlib import Path
import re
from xml.etree import ElementTree as ET
from zipfile import ZipFile

import next_major_servicing as base
from next_major_servicing import checksum, exact, require
from pack_integrations import INTEGRATIONS, OBSERVABILITY


MODULES = (*INTEGRATIONS, *OBSERVABILITY, "Abp.Extension", "Abp.Web.Extension", "Abp.SqlSugar", "Abp.Infrastructure")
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


def checked(path, digest):
    data = exact(path)
    require(checksum(data) == digest, f"摘要不符 {path}")
    return data


def read(path):
    return json.loads(exact(path))


def archive(directory, row):
    path = directory / row["path"]
    require(path.resolve().is_relative_to(directory), f"包路径越界 {path}")
    checked(path, row["sha256"])
    return path


def identity(path):
    with ZipFile(path) as package:
        spec, = [p for p in package.namelist() if p.endswith(".nuspec")]
        meta = ET.fromstring(package.read(spec)).find("{*}metadata")
        return meta.findtext("{*}id"), meta.findtext("{*}version")


def verify_framework(path, digest):
    lock = json.loads(checked(path, digest))
    names = {"Du." + name for name in (*base.CORE, *base.MODULES)}
    require(lock["mode"] == "local-servicing" and lock["publicRelease"] is False
            and lock["source"]["commit"] == base.COMMIT and lock["source"]["tree"] == base.TREE
            and re.fullmatch(r"10\.6\.0-preview\.1\.servicing\.[0-9]{8}\.[1-9][0-9]*", lock["version"])
            and names == set(lock["packages"]) and set(lock["reuse"]) == {"Du.AutoMapper", "Du.AutoMapper.Collection"},
            "框架模式、源码、版本或全集不符")
    for name, row in (lock["packages"] | lock["reuse"]).items():
        version = row["version"]
        if name in names:
            require(version == lock["version"], f"框架混批 {name}")
            symbols = archive(path.parent, row["symbols"])
            require(identity(symbols) == (name, version), f"符号身份不符 {name}")
        package = archive(path.parent, row)
        require(identity(package) == (name, version), f"框架身份不符 {name}")
    return lock


def verify_mirror(directory, hashes):
    require(directory.resolve() == directory and directory.is_dir(), "离线源路径不符")
    require({p.name for p in directory.iterdir()} == set(hashes), "离线源多件或缺件")
    for file, digest in hashes.items():
        path = directory / file
        checked(path, digest)
        name, _ = identity(path)
        require(file.endswith(".nupkg") and name.lower() != "abp" and not name.lower().startswith(("du.", "abp.")),
                f"第三方源不得含受管包 {file}")


def update_edge(path, name, old, new):
    data = exact(path)
    if name == "Abp.Zero.Common":
        require(checksum(data) == "c56a943a564a17c42fa3af6bb78d555563d63d4866cc05e867cd20a4c5ba160b",
                "原始构建属性摘要不符")
    edge = f'<PackageReference Include="Du.{name}" Version="[{old}]"'.encode()
    require(data.count(edge) == 1, f"预期唯一精确依赖 {path} {name}")
    path.write_bytes(data.replace(edge, edge.replace(old.encode(), new.encode())))


def closure(roots, records):
    pending, reached = list(roots), set()
    while pending:
        name = pending.pop()
        if name in reached:
            continue
        reached.add(name)
        for key, requested in records[name]["dependencies"].items():
            if key.startswith("Du."):
                require(key in records and requested == f"[{records[key]['version']}]", f"{name} 依赖错批 {key}")
                pending.append(key)
    return reached


def verify_graph(assets, cache, allowed, mirror, hashes):
    graph = read(assets)
    require(set(graph["targets"]) == {"net10.0"} and set(graph["packageFolders"]) == {str(cache)},
            f"目标或包缓存不符 {assets}")
    rows = {}
    seen = set()
    for key, entry in graph["libraries"].items():
        if entry["type"] == "project":
            continue
        name, version = key.split("/")
        folder = cache / entry["path"]
        require(folder.resolve().is_relative_to(cache), f"包缓存越界 {key}")
        file = f"{name}.{version}.nupkg".lower()
        source = read(folder / ".nupkg.metadata")["source"]
        if name in allowed:
            row = allowed[name]
            require(version == row["version"] and source == row["source"], f"{key} 来源或版本不符")
            seen.add(name)
            digest = row["sha256"]
        else:
            require(not name.lower().startswith(("du.", "abp.")) and name.lower() != "abp" and
                    source == str(mirror) and file in hashes, f"{key} 非核准第三方包")
            digest = hashes[file]
        checked(folder / file, digest)
        rows[key] = dict(sha256=digest, source=source)
    require(seen == allowed.keys(), f"{assets} 实际受管包与角色不符 {seen ^ allowed.keys()}")
    require(not any(log["code"] in ("NU1603", "NU1605", "NU1608") or log["level"] == "Error"
                    for log in graph.get("logs", [])), f"{assets} 存在近似还原、降级或依赖冲突")
    return rows


def mirror_check(source):
    found = {}
    for path in source.iterdir():
        require(path.suffix == ".nupkg" and path.is_file() and not path.is_symlink(), f"镜像文件不符 {path}")
        name, _ = identity(path)
        if name.lower().startswith(("du.", "abp.")) or name.lower() == "abp":
            found[path.name] = checksum(exact(path))
    require(found == SIGNED, "本机镜像与签后框架清单不符")


def verify_feed(feed, receipt_path, receipt_sha256):
    # 原始回执的独立摘要绑定包名、版本和资产，不能从待验目录推断允许的组合。
    receipt = json.loads(checked(receipt_path, receipt_sha256))
    items = receipt["packages"]
    require(len(items) == 15 and set(MODULES) < items.keys() and
            all(name.lower() != "abp.automapper" for name in items) and
            set(feed.iterdir()) == {feed / i["file"] for i in items.values()},
            "十五包清单不符")
    for name, item in items.items():
        version = receipt["version"]
        path = feed / f"Du.{name}.{version}.nupkg"
        require(path.name == item["file"] and path.parent == feed, f"文件名不符 {name}")
        checked(path, item["sha256"])
        require(identity(path) == ("Du." + name, version), f"包身份不符 {name}")
        with ZipFile(path) as z:
            files = z.namelist()
            asset = item["asset"]
            assembly = name if name in MODULES else "Abp.AutoMapper"
            require(asset == f"lib/net10.0/{assembly}.dll" and len(files) == len(set(files)) and
                    [p for p in files if p.lower().endswith(".dll")] == [asset] and
                    checksum(z.read(asset)) == item["assetSha256"] and
                    not any(p.startswith("lib/") and not p.startswith("lib/net10.0/") for p in files),
                    f"程序集不符 {name}")
            if assembly == "Abp.AutoMapper":
                require({"LICENSE.md", "UPSTREAM.md"} <= set(files), "历史适配器缺少许可或来源说明")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("feed", type=Path, help="历史十五包目录")
    parser.add_argument("receipt", type=Path, help="原始回执")
    parser.add_argument("receipt_sha256", help="独立保存的回执 SHA-256")
    args = parser.parse_args()
    verify_feed(args.feed, args.receipt, args.receipt_sha256)
    print("十五包归档与锁定回执一致。")
