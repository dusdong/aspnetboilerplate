# 10.6 基础包本地制备

`pack_base.py` 只用于独立制备十个 `net10.0` 基础包，不发包。映射适配器、引擎和集合不参与本阶段。复验已发预览和旧补丁使用[各批原入口](README.next-major.md)。

## 先确认输入

从受信的公开生产树取得完整提交、Git 树和具名分支，核对 `origin`、工具及上游单独提供的清单摘要。必须在执行前核实脚本字节。准备 Python 3.11 以上、SDK 10.0.405、.NET 与 ASP.NET Core 10.0.16。使用独立的临时目录、用户目录和缓存，保持检出字节与 Git 一致。仅需本仓、五核心签后契约文件和已核的公开离线包，无需映射锁或私有组件。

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

## 制备和交接

在经典仓根运行。下列路径变量使用无链接绝对路径，`out` 须在检出和离线源之外且尚不存在。每次制备独占输出目录。

```sh
python3 -B nupkg/pack_base.py --input "$plan" --input-sha256 "$approved_sha" \
  --core-baseline "$core_baseline" --mirror "$mirror" --output "$out"
```

输入与受控源码不一致、缺件、来源或精确边不符时停止。保留失败目录，先看 `base/commands.jsonl` 和 `base/logs/`。成功时独立核对 `base/manifest.json`、`base/export.json` 及 `feed/`、`symbols/` 的十对归档。源码提交标识产品树，执行工具另按清单绑定。普通工程求值不能替代实际普通构建，交接前还须核对同目标 API、独立空缓存还原、代表性消费者和实际装载摘要。发布、远端取件与完整映射消费另验。

回归入口为 `python3 -B -m unittest discover -s nupkg/tests -p 'test_pack_base.py' -v` 及 `python3 -B -m unittest discover -s nupkg/tests -p 'test_next_major*.py' -v`。
