""".NET 10 候选制包与独立核验共用的符号规则。"""

from pathlib import Path
import shutil
from urllib.parse import quote

VERSION = "10.6.0-preview.1"
TFM = "net10.0"
REPOSITORY = "https://github.com/dusdong/aspnetboilerplate.git"
RAW_REPOSITORY = "https://raw.githubusercontent.com/dusdong/aspnetboilerplate/"
CORE = ("Abp", "Abp.Web.Common", "Abp.AspNetCore", "Abp.EntityFramework.Common", "Abp.EntityFrameworkCore")
MODULES = ("Abp.AutoMapper", "Abp.Castle.Log4Net", "Abp.AspNetCore.SignalR", "Abp.Zero.Common",
           "Abp.ZeroCore", "Abp.ZeroCore.EntityFrameworkCore")


def prepare_inspector(directory):
    directory.mkdir()
    project = directory / "inspect-next-major.csproj"
    shutil.copyfile(Path(__file__).with_name("inspect-next-major.cs"), directory / "Program.cs")
    project.write_text(
        '<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net10.0</TargetFramework>'
        '<OutputType>Exe</OutputType><ImplicitUsings>enable</ImplicitUsings><Nullable>enable</Nullable>'
        '</PropertyGroup></Project>\n', encoding="utf-8",
    )
    return project


def resolve_source(document, mappings, commit):
    name = document["name"]
    path = quote(name.removeprefix("/_/"), safe="/")
    expected = f"{RAW_REPOSITORY}{commit}/{path}"
    if name in mappings:
        url = mappings[name]
    else:
        matches = sorted((key for key in mappings if key.endswith("*") and name.startswith(key[:-1])),
                         key=len, reverse=True)
        if not matches:
            return None, "pdb.sourceLink.unmapped"
        key = matches[0]
        url = mappings[key][:-1] + quote(name[len(key) - 1:], safe="/")
    if url != expected:
        return None, "pdb.sourceLink.commit" if not url.startswith(f"{RAW_REPOSITORY}{commit}/") \
            else "pdb.sourceLink.path"
    return url, None


def document_rows(inspection, commit):
    issues = inspection["issues"].copy()
    mappings = inspection["sourceLink"]["documents"]
    prefix = f"{RAW_REPOSITORY}{commit}/"
    for index, (key, url) in enumerate(mappings.items(), 1):
        if not url.startswith(prefix):
            issues.append(f"pdb.sourceLink.commit[{index}]")
        elif url != prefix + quote(key.removeprefix("/_/"), safe="/*"):
            issues.append(f"pdb.sourceLink.path[{index}]")
    documents = inspection["documents"]
    if not documents:
        issues.append("pdb.documents.empty")
    rows = []
    for document in documents:
        row = {key: document[key] for key in ("row", "name", "algorithm", "hash")}
        row["source"] = ("generated" if document["generated"]
                         else "embedded" if document["embedded"] else "sourceLink")
        issue_prefix = f"pdb.documents[{row['row']}]."
        if any(issue.startswith(issue_prefix) for issue in issues):
            row.update(status="mismatch", reason="pdb.documents.invalid")
        elif document["embedded"]:
            row.update(status="verified")
        else:
            url, reason = resolve_source(document, mappings, commit)
            if reason:
                row.update(status="mismatch", reason=reason)
            else:
                row.update(status="pending", url=url)
        rows.append(row)
    return issues, rows
