"""从十一对候选归档及其 Source Link URL 独立验证符号与源码。"""

import argparse
from collections import defaultdict
from concurrent.futures import ThreadPoolExecutor, as_completed
from hashlib import new as source_hash, sha256
from http.client import HTTPException, IncompleteRead
import json
import os
from pathlib import Path
import re
import subprocess
import sys
from tempfile import NamedTemporaryFile, TemporaryDirectory
from urllib.error import HTTPError, URLError
from urllib.request import HTTPRedirectHandler, Request, build_opener
from xml.etree import ElementTree as ET
from zipfile import BadZipFile, ZipFile

from next_major_symbols import CORE, MODULES, REPOSITORY, TFM, VERSION, document_rows, prepare_inspector

COUNT_KEYS = ("documents", "verified", "failed", "pending", "sourceLink", "embedded", "generated")
MAX_SOURCE_BYTES = 16 * 1024 * 1024


class NoRedirect(HTTPRedirectHandler):
    def redirect_request(self, request, stream, code, message, headers, url):
        return None


def write_atomic(path, data):
    with NamedTemporaryFile(dir=path.parent, delete=False) as stream:
        staged = Path(stream.name)
        try:
            stream.write(data)
            stream.close()
            staged.replace(path)
        finally:
            staged.unlink(missing_ok=True)


def archive_member(path, package, member, commit):
    with path.open("rb") as stream:
        archive_digest = sha256(stream.read()).hexdigest()
        stream.seek(0)
        with ZipFile(stream) as archive:
            files = [item for item in archive.namelist() if not item.endswith("/")]
            specs = [item for item in files if item.endswith(".nuspec")]
            if len(set(files)) != len(files) or len(specs) != 1 or member not in files:
                raise ValueError("archive.members")
            metadata = ET.fromstring(archive.read(specs[0])).find("{*}metadata")
            if metadata is None:
                raise ValueError("archive.nuspec")
            repo = metadata.find("{*}repository")
            if (metadata.findtext("{*}id") != package or metadata.findtext("{*}version") != VERSION or
                    repo is None or any(repo.get(key) != value for key, value in
                                       {"type": "git", "url": REPOSITORY, "commit": commit}.items())):
                raise ValueError("archive.identity")
            return archive_digest, archive.read(member)


def inspect_package(name, options, directory, inspector, env):
    package = f"Du.{name}"
    report = {"issues": [], "documents": []}
    for suffix, folder, extension in (("nupkg", options.feed, "dll"), ("snupkg", options.symbols, "pdb")):
        file = f"{package}.{VERSION}.{suffix}"
        member = f"lib/{TFM}/{name}.{extension}"
        try:
            archive_digest, data = archive_member(folder / file, package, member, options.commit)
        except ValueError as error:
            report["issues"].append(f"{suffix}.{error}")
        except (BadZipFile, ET.ParseError, OSError, RuntimeError):
            report["issues"].append(f"{suffix}.archive.unreadable")
        else:
            report[suffix] = {"name": file, "sha256": archive_digest}
            report[extension] = {"path": member, "sha256": sha256(data).hexdigest()}
            (directory / f"{name}.{extension}").write_bytes(data)
    if report["issues"]:
        return report
    result = subprocess.run([options.dotnet, inspector, directory / f"{name}.dll", directory / f"{name}.pdb"],
                            env=env, cwd=directory, capture_output=True)
    if result.returncode:
        report["issues"].append("dll.pdb.invalidMetadata")
        return report
    inspection = json.loads(result.stdout)
    report["pdb"]["codeViewPath"] = inspection["pdb"]["Path"]
    if inspection["assembly"]["name"] != name or inspection["target"] != ".NETCoreApp,Version=v10.0":
        report["issues"].append("dll.assembly.identity")
    issues, rows = document_rows(inspection, options.commit)
    report["issues"].extend(issues)
    report["documents"] = rows
    return report


def fetch_url(url, timeout):
    request = Request(url, headers={"User-Agent": "Du-Abp-SourceLink-Verification", "Accept-Encoding": "identity"})
    with build_opener(NoRedirect()).open(request, timeout=timeout) as response:
        if response.status != 200 or response.geturl() != url:
            raise ValueError("http.response")
        length = response.headers.get("Content-Length", "")
        declared = None
        if not response.headers.get("Transfer-Encoding") and length.isascii() and length.isdecimal():
            declared = int(length)
            if declared > MAX_SOURCE_BYTES:
                raise ValueError("http.size")
        data = response.read(MAX_SOURCE_BYTES + 1)
        if len(data) > MAX_SOURCE_BYTES:
            raise ValueError("http.size")
        if declared is not None and len(data) < declared:
            raise IncompleteRead(data, declared - len(data))
        return data


def verify_download(identity, cache, timeout):
    url, algorithm, expected = identity
    target = cache / sha256(json.dumps(identity).encode("utf-8")).hexdigest()
    if target.is_file() and source_hash(algorithm, target.read_bytes()).hexdigest() == expected:
        return {"status": "verified", "verifiedBy": "httpsCache"}
    try:
        data = fetch_url(url, timeout)
    except HTTPError as error:
        return {"status": "pending", "reason": f"http.{error.code}"}
    except (URLError, HTTPException, OSError):
        return {"status": "pending", "reason": "http.interrupted"}
    except ValueError as error:
        return {"status": "mismatch", "reason": str(error)}
    if source_hash(algorithm, data).hexdigest() != expected:
        return {"status": "mismatch", "reason": "http.digest"}
    write_atomic(target, data)
    return {"status": "verified", "verifiedBy": "https"}


def download_sources(report, options):
    batch = {name: [package.get(key, {}).get("sha256") for key in ("nupkg", "snupkg")]
             for name, package in report["packages"].items()}
    batch_hash = sha256(json.dumps((report["schema"], report["commit"], batch), sort_keys=True).encode("utf-8"))
    cache = options.work / "responses" / batch_hash.hexdigest()
    cache.mkdir(parents=True, exist_ok=True)
    downloads = defaultdict(list)
    for package in report["packages"].values():
        for row in package["documents"]:
            if row["status"] == "pending":
                downloads[(row["url"], row["algorithm"], row["hash"])].append(row)
    executor = ThreadPoolExecutor(max_workers=options.jobs)
    try:
        pending = {executor.submit(verify_download, key, cache, options.timeout): key for key in downloads}
        for future in as_completed(pending):
            for row in downloads[pending[future]]:
                row.update(future.result())
    finally:
        executor.shutdown(cancel_futures=True)


def count_report(report):
    report["counts"] = dict.fromkeys(COUNT_KEYS, 0)
    for package in report["packages"].values():
        documents = package["documents"]
        counts = {
            "documents": len(documents),
            "verified": sum(row["status"] == "verified" for row in documents),
            "failed": sum(row["status"] == "mismatch" for row in documents),
            "pending": sum(row["status"] == "pending" for row in documents),
            **{kind: sum(row["source"] == kind for row in documents)
               for kind in ("sourceLink", "embedded", "generated")},
        }
        package["counts"] = counts
        for key, value in counts.items():
            report["counts"][key] += value


def verify(options):
    options.work.mkdir(parents=True, exist_ok=True)
    with TemporaryDirectory(prefix="inspect-", dir=options.work) as staging:
        directory = Path(staging)
        env = {**os.environ, "DOTNET_CLI_HOME": str(directory / "home"), "TMPDIR": str(directory),
               "TEMP": str(directory), "TMP": str(directory), "NUGET_PACKAGES": str(directory / "packages"),
               "NUGET_HTTP_CACHE_PATH": str(directory / "http-cache"), "NUGET_SCRATCH": str(directory / "nuget-scratch"),
               "NUGET_PLUGINS_CACHE_PATH": str(directory / "plugins-cache"), "DOTNET_CLI_TELEMETRY_OPTOUT": "1",
               "DOTNET_NOLOGO": "1", "MSBUILDDISABLENODEREUSE": "1"}
        project = prepare_inspector(directory / "tool")
        config = directory / "NuGet.Config"
        config.write_text("<configuration><packageSources><clear /></packageSources></configuration>\n", encoding="utf-8")
        build = subprocess.run([options.dotnet, "build", project, "--configfile", config, "--disable-build-servers",
                                "-c", "Release"], env=env, cwd=directory, capture_output=True)
        if build.returncode:
            raise ValueError("无法构建符号检查器，请核对独立目录使用的 .NET 10 SDK")
        inspector = project.parent / "bin" / "Release" / TFM / "inspect-next-major.dll"
        report = {"schema": 1, "commit": options.commit, "version": VERSION, "packages": {}}
        for name in (*CORE, *MODULES):
            report["packages"][f"Du.{name}"] = inspect_package(name, options, directory, inspector, env)
    try:
        download_sources(report, options)
    finally:
        count_report(report)
        write_atomic(options.output, (json.dumps(report, ensure_ascii=False, indent=2) + "\n").encode("utf-8"))
    counts = report["counts"]
    invalid = [name for name, package in report["packages"].items() if package["issues"]]
    print(f"{len(report['packages'])} 包，文档 {counts['documents']}，核实 {counts['verified']}，"
          f"不匹配 {counts['failed']}，待取件 {counts['pending']}")
    if invalid:
        print("符号或归档检查失败：" + "、".join(invalid), file=sys.stderr)
    return int(bool(invalid or counts["failed"] or counts["pending"]))


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--commit", required=True)
    parser.add_argument("--feed", required=True, type=Path)
    parser.add_argument("--symbols", required=True, type=Path)
    parser.add_argument("--output", required=True, type=Path)
    parser.add_argument("--work", required=True, type=Path)
    parser.add_argument("--dotnet", default="dotnet")
    parser.add_argument("--jobs", type=int, choices=range(1, 17), default=8)
    parser.add_argument("--timeout", type=int, choices=range(1, 61), default=20)
    options = parser.parse_args()
    if not re.fullmatch(r"[a-f0-9]{40}", options.commit):
        parser.error("--commit 需要完整小写 Git SHA")
    for attribute in ("feed", "symbols", "output", "work"):
        setattr(options, attribute, getattr(options, attribute).resolve())
    try:
        return verify(options)
    except KeyboardInterrupt:
        print("取件已中断，可使用同一工作目录续核", file=sys.stderr)
        return 130
    except (OSError, ValueError, KeyError):
        print("核验环境、归档或输出失败，请核对 SDK、归档格式和输出目录", file=sys.stderr)
        return 1


if __name__ == "__main__":
    raise SystemExit(main())
