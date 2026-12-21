# 10.6 基础包本地制备

`pack_base.py` 用于独立制备十个 `net10.0` 基础包，不发包。映射适配器、引擎和集合不参与本阶段。复验已发预览和旧补丁使用[各批原入口](README.next-major.md)。

## 公司内部生产候选

公司内部生产候选，供同一主体自有系统内部构建、部署、备份与恢复。当前流程不授权外发或跨主体交付。第三方和开源许可下的已有权利不变。符号按源码管理。

仅在独立新批的工作树计划中同时指定 `"mapperLine": "Mit14"`、`"purpose": "internal-production"`，复核版本占用和输入摘要，再给下方制备命令加 `--purpose internal-production`。计划与命令必须一致。省略两处用途字段和选项时沿用本地预验。历史版本及已核归档用原提交、原工具和原锁复验，已产件不得同号重制。

内部批在 `base/manifest.json` 的 `source.purpose` 记录用途，`publicRelease` 仍为 false。两种归档的 nuspec 均带用途说明，主包 README 保留输入摘要和基点说明，保留仓库 LICENSE.md，去掉图标及其链接。逐件核验归档后，交接清单须保留完整 source 及主包、符号包各自的相对路径与摘要。仅使用受控离线源和隔离缓存，符号不得外送。

## 先确认输入

从受信的公开生产树取得完整提交、Git 树和具名分支，核对 `origin`、工具及上游单独提供的清单摘要。必须在执行前核实脚本字节。准备 Python 3.11 以上、SDK 10.0.405、.NET 与 ASP.NET Core 10.0.16。使用独立的临时目录、用户目录和缓存，默认要求生产输入与 Git 提交逐字节一致。仅需本仓、五核心签后契约文件和已核的公开离线包，无需映射锁或私有组件。

输入为 UTF-8 JSON。首次制备前按现有契约和经核准的实际图生成并独立冻结下列字段。对外依赖从同目标 nuspec 和制包用的 `project.assets.json` 分别提取，不能用消费应用的图推测制包工具依赖。

| 字段 | 取值 |
| --- | --- |
| `commit`、`tree`、`branch` | 分别取 `git rev-parse HEAD`、`git rev-parse 'HEAD^{tree}'`、`git symbolic-ref HEAD` |
| `version` | 整批使用未占用的 `10.6.0-preview.1.unified.YYYYMMDD.N`，N 为正整数。先查本地候选账目，实物变化须换号。工具不查询或保留远端版本 |
| `tools` | `nupkg/pack_base.py`、`nupkg/pack-next-major.py`、`nupkg/next_major_symbols.py`、`nupkg/inspect-next-major.cs` 的仓内相对路径到 SHA-256 |
| `coreBaselineSha256` | 发行仓归档 `2026-12-11-target-next-major-core-net10-only` 中 `core-baseline.json` 的 SHA-256 |
| `projects` | 下表各 ID 到对象。每项 `dependencies` 为直接内部包 ID 到 `[本批精确版本]`，`external` 为外部 nuspec 直接依赖 ID 到原版本表达式，`assets` 为该工程制包还原的全部外部 `ID/版本` 数组，包含工具。空对象和空数组保留 |
| `archives` | 全部 `assets` 去重后以 `ID/版本` 对应原始 nupkg 的 SHA-256。平面离线目录仅放这些包，文件名使用小写 `id.版本.nupkg`。所有摘要为小写十六进制 |

下表两列均省略 `Du.`。即使通过间接路径也能找到 Abp，AspNetCore 的直连仍须保留。

| ID | 内部直连 |
| --- | --- |
| Abp | 无 |
| Abp.Web.Common | Abp |
| Abp.AspNetCore | Abp、Abp.Web.Common |
| Abp.EntityFramework.Common | Abp |
| Abp.EntityFrameworkCore | Abp.EntityFramework.Common |
| Abp.Castle.Log4Net、Abp.AspNetCore.SignalR、Abp.Zero.Common | 各直连 Abp |
| Abp.ZeroCore | Abp.Zero.Common |
| Abp.ZeroCore.EntityFrameworkCore | Abp.EntityFrameworkCore、Abp.ZeroCore |

## 依赖选择

十项目末尾导入 [BaseBuild.props](../src/Abp/BaseBuild.props)。普通工程、14/11 统一源码和显式制包使用同一组升级。只有 `DuUnified=true` 且引擎与集合为既有 16.2.0/13.0.0 统一预览版本的源码构建保留原声明，历史复验仍用原锁、原提交和原工具。

2026-12-21 按 [NuGet 官方版本索引](https://api.nuget.org/v3/index.json)和归档内目标逐项复核。查看实际声明时须在项目导入完成后求值。版本下限还须核对成品 nuspec，不能仅凭原始 csproj 或应用直接引用判断。

| 依赖 | 选择依据 |
| --- | --- |
| EF Core、Relational、Design，ASP.NET Core MVC NewtonsoftJson 和 Razor RuntimeCompilation | 10.0.16。上述 11.0.1 的 DLL 只提供 net11.0 |
| Microsoft.Extensions.Caching.Memory、Microsoft.Extensions.Options、System.Collections.Immutable、System.Configuration.ConfigurationManager、System.Runtime.Serialization.Formatters 和 System.Text.Json | 11.0.1。均提供 net10.0 资产，由实包消费者加载验证。共享框架仍为 .NET 与 ASP.NET Core 10.0.16 |
| Castle.Windsor.MsDependencyInjection | 4.1.0 升至 6.0.0，独立核对原已解析为 6.0.0 的 Castle.Windsor |
| log4net、NUglify、System.Linq.Dynamic.Core、TimeZoneConverter | 分别为 3.6.0、1.24.1、1.8.1、8.0.1。原 Windows 时区映射优先，内嵌表未收录的新增 ID 使用依赖提供的映射 |
| 私有构建依赖 | ConfigureAwait.Fody 3.4.1，Microsoft.SourceLink.GitHub 11.0.101。仅在上述十项目中合并重复的 SourceLink 声明 |

新线的直接依赖应避免被调用方较低的直接版本覆盖。例如把 TimeZoneConverter 锁在 7.2.0 会导致 NU1605。复核时要分开检查生产和消费图。

### 代码生成工具的私有依赖

Microsoft.VisualStudio.Web.CodeGeneration.Design 10.0.3 原图引入 NuGet.Packaging 和 NuGet.Protocol 6.12.1，命中 [GHSA-g4vj-cjjj-v7hg](https://github.com/advisories/GHSA-g4vj-cjjj-v7hg)。在上述新依赖组合中，仅 Abp 增加一条 `PrivateAssets="all"` 的 [NuGet.ProjectModel 6.12.5](https://www.nuget.org/packages/NuGet.ProjectModel/6.12.5) 引用。沿 DependencyResolver.Core、Protocol 到 Packaging 统一到同分支修订，保留现有代码生成器和成品依赖。九个 NuGet 工具程序集的版本由 6.12.1.1 升至 6.12.5.1，公开类型和成员清单一致。此项仅修补原工具链，不迁往其他工具分支。

按 [NuGet 全球公告索引](https://apiprod-mscdn.azureedge.net/v3/vulnerabilities/index.json)核对普通、统一源码、制包和单根消费图。检查 Abp 的 `project.assets.json` 解析为 6.12.5，成品 nuspec 和消费者不引入这些工具包。用隔离副本实测代码生成时还需分开核对外部驱动。独立安装的 dotnet-aspnet-codegenerator 10.0.3 自带 NuGet 6.12.1，本项目私有引用不能替换其内置依赖。

## 制备和交接

在经典仓根运行。下列路径变量使用无链接绝对路径，`out` 须在检出和离线源之外且尚不存在。每次制备独占输出目录。

```sh
python3 -B nupkg/pack_base.py --input "$plan" --input-sha256 "$approved_sha" \
  --core-baseline "$core_baseline" --mirror "$mirror" --output "$out"
```

使用未提交源码时，先按上表生成输入草案 `$draft`。在经典仓根把基点与实际输入的差异写入独立的新清单。

```sh
python3 -B - "$draft" "$plan" <<'PYTHON'
import json
from pathlib import Path
import sys

sys.path.insert(0, "nupkg")
from pack_base import worktree_inputs

plan = json.loads(Path(sys.argv[1]).read_bytes())
plan["worktree"] = worktree_inputs(plan["commit"])
with Path(sys.argv[2]).open("x", encoding="utf-8") as stream:
    json.dump(plan, stream, ensure_ascii=False, indent=2)
PYTHON
```

`worktree.files` 包含十项目与指定公共构建文件的仓内路径及 SHA-256，包括未被 Git 忽略的新文件。`worktree.changes` 按基点记录 `added`、`modified`、`deleted`。删除项不导出。先复核差异、未跟踪输入及工具，再从外部取得核准摘要。显式加入 `--worktree`，缺少开关或缺少工作树清单均拒绝。

```sh
python3 -B nupkg/pack_base.py --worktree --input "$plan" --input-sha256 "$approved_sha" \
  --core-baseline "$core_baseline" --mirror "$mirror" --output "$out"
```

本机工作树模式下，包内仓库提交仅标识基点。包内说明记录输入摘要，符号嵌入实际源码，Source Link 映射为空。制备前后复核文件集合和字节。接收方须核对原输入清单、对应差异和实际归档，不能按基点认定所有文件均可从远端取得。

输入与受控源码不一致、缺件、来源或精确边不符时停止。保留失败目录，先看 `base/commands.jsonl` 和 `base/logs/`。成功时独立核对 `base/manifest.json`、`base/export.json` 及 `feed/`、`symbols/` 的十对归档。默认模式由源码提交标识产品树，执行工具另按清单绑定。普通工程求值不能替代实际普通构建，交接前还须核对同目标 API、独立空缓存还原、代表性消费者和实际装载摘要。发布、远端取件与完整映射消费另验。

回归入口为 `python3 -B -m unittest discover -s nupkg/tests -p 'test_pack_base.py' -v` 及 `python3 -B -m unittest discover -s nupkg/tests -p 'test_next_major*.py' -v`。
