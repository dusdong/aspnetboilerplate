# 10.6.0-preview.1 候选制包

仅制备不含映射的十个基础包时，使用[独立本地入口](README.base.md)。

这个入口从同一干净的框架提交生产 `10.6.0-preview.1` 的十一对 `net10.0` 归档。需要 Python 3.11 或以上、仓库 `global.json` 锁定的 .NET SDK `10.0.405`，以及 `.NET` 与 `ASP.NET Core` 共享框架 `10.0.16`。制包使用协调仓 OpenSpec 变更 `align-framework-runtime-version-lines` 的候选映射，以及原归档保管的同目标签后 `core-baseline.json`。历史 `11.0.0-preview.1` 使用该批登记的框架提交、映射和实物独立复算。

制包检出须保留 Git blob 的原字节。Git 状态干净时，`core.autocrlf=true` 仍可能把 LF 转为 CRLF，改变嵌入资源和 PDB 源码摘要。使用下列命令在首次检出前设置换行策略。将 `coordinator` 指向协调仓，将 `coordinator_commit` 设为记录本批框架 gitlink 的完整协调仓提交。为 `candidate_source` 和 `candidate_output` 选择开发卷上两个独立的新绝对路径。

```sh
set -eu
coordinator="$(git -C "$coordinator" rev-parse --show-toplevel)"
candidate_mapping="$coordinator/openspec/changes/align-framework-runtime-version-lines/candidate-mapping.json"
core_baseline="$coordinator/openspec/changes/archive/2026-12-11-target-next-major-core-net10-only/core-baseline.json"
test -f "$candidate_mapping"
test -f "$core_baseline"

candidate_commit="$(git -C "$coordinator" rev-parse --verify "${coordinator_commit}:aspnetboilerplate")"
candidate_branch=dev
candidate_ref="refs/heads/$candidate_branch"
git clone --config core.autocrlf=false --config core.eol=lf \
  --branch "$candidate_branch" --single-branch \
  https://github.com/dusdong/aspnetboilerplate.git "$candidate_source"

cd "$candidate_source"
test "$(git config --get core.autocrlf)" = false
test "$(git config --get core.eol)" = lf
test "$(git symbolic-ref HEAD)" = "$candidate_ref"
test "$(git rev-parse HEAD)" = "$candidate_commit"
test "$(git rev-parse "$candidate_ref")" = "$candidate_commit"
test "$(git rev-parse "refs/remotes/origin/$candidate_branch")" = "$candidate_commit"
test -z "$(git status --porcelain --untracked-files=all)"
```

正式生产核对的是 `refs/heads/dev` 与协调仓 gitlink 指向的提交。校验失败时，先核对实际分支尖端和协调仓登记。试制可将 `candidate_branch` 设为维护 fork 的试制分支，并将 `candidate_commit` 设为该分支已登记的完整提交，沿用相同核对步骤。可用 `git ls-files --eol -- src` 检查检出换行。发现 `i/lf w/crlf` 时，使用上述配置重新克隆到新目录。

在候选检出根目录执行。先生产五核心，供单目标消费者启动。第二步继续使用同一个输出目录，用五份已核对的核心实包按顺序制取六个配套模块。

```sh
python3 -B nupkg/pack-next-major.py core \
  --commit "$candidate_commit" --branch "$candidate_ref" \
  --mapping "$candidate_mapping" --core-baseline "$core_baseline" --output "$candidate_output"

python3 -B nupkg/pack-next-major.py modules \
  --commit "$candidate_commit" --branch "$candidate_ref" \
  --mapping "$candidate_mapping" --core-baseline "$core_baseline" --output "$candidate_output"
```

五核心结束后，`feed/` 含主包，`symbols/` 含符号包，`core-nupkg.sha256` 可从 `feed/` 运行 `shasum -a 256 -c`。完成配套模块后，`nupkg.sha256` 覆盖全部十一件。`core/` 和 `modules/` 记录各自还原、构建、制包、资源、包成员、PDB 和源文件核对结果。重新尝试时使用新的输出目录。

制包通过显式 MSBuild 属性和后置导入将源码项目引用换为精确候选包。每包先用独立缓存还原并核对包源、精确版本、包字节和编译及运行资产，然后使用该还原结果构建。`Du.Abp.AspNetCore` 主包和符号包的 `net10.0` 依赖组须声明 NewtonsoftJson 下限 `10.0.16`。除十一件框架候选外，独立引擎、Collection 和第三方包从 nuget.org 还原。普通构建仍按原项目与程序集身份运行。

五核心的公开及受保护 API 用协调仓 `docs/maintenance/baseline-tools/ApiInventory.csproj` 对主包所含 DLL 逐件抽取。先按 `core-baseline.json` 验证基线 API 文件的摘要，再比较程序集身份、类型和成员签名及资源名。制包还按同一基线核对每项资源的载荷摘要。

制包工具开发期间，可为同一组命令都传入 `--local-preflight`，使用独立的预验输出目录。此模式要求 HEAD 和登记分支仍指向编入的框架源提交，差异仅限制包工具和说明，逐个非嵌入源码记录仍与 Git blob 核对。清单在 `source.mode` 标为 `local-preflight`，`source.toolCommit` 为 null，工具输入按实际字节登记。每件归档的 nuspec 都有本地预验标记。提交制包工具并从最终生产提交的干净检出重新制包，方可进入正式冻结和发行流程。

## 符号配对和源码取件

显式制包启用 Roslyn 确定性源根映射。Git 源码使用 `/_/`，中间产物中的源码使用 `/_generated/<程序集>/`。现有 ConfigureAwait.Fody 编织保留。Fody 6.9.3 使用实际符号文件重写 CodeView，默认 `obj` 目录也会生成绝对路径。新线编译在编织完成后、复制输出和归档前核对 Portable PDB ID 和 PE 校验和，并将已确认指向本次中间 PDB 的 CodeView 路径写为文件名。这个步骤仅接受当前编译的未签名中间产物，保留 CodeView ID、PDB 和其他 DLL 数据。任一条件不符时制包失败。不同绝对根的试制得到相同的 PDB、文档摘要和调试标识。Fody 的 PE 布局和归档时间仍可能影响整件字节，使用同批清单核对摘要。

制包检查按 Portable PDB 文档表逐行对账。嵌入与生成记录从 PDB 解压并按文档声明的算法复算。生成记录必须附带可校验的嵌入内容。其余记录须由包内 Source Link 指到维护 fork 的生产 SHA 和对应仓内路径，并与该提交的 Git blob 比较。各阶段 `staging/<程序集>/inspect.json` 记录逻辑路径、行号、算法、摘要及核对结果。

接收者将 `verify-next-major-symbols.py`、`next_major_symbols.py`、`inspect-next-major.cs` 复制到独立目录，准备 .NET 10 SDK 和 Python 3.11 或以上版本。依据另行取得的批次清单确认输入摘要，再从独立目录运行以下命令。

```sh
python3 -B ./verify-next-major-symbols.py \
  --commit "$candidate_commit" --feed "$candidate_output/feed" \
  --symbols "$candidate_output/symbols" --output "$verification_report" \
  --work "$verification_work" --jobs 8 --timeout 20
```

核验器重读十一份主包、符号包、DLL 和 Portable PDB。它按文档实际映射解析出的固定 HTTPS URL 请求文件，并记录逐包归档及成员摘要、文档总数、来源类别和每项结果。校验全部通过时退出 0。归档或配对问题保留在逐包 `issues`。已验证的嵌入与生成记录直接计入 `verified`。远端内容摘要不符计入 `failed`。服务错误、重定向或连接中断计入 `pending`，阻止退出 0。路径诊断使用包成员、逻辑路径或文档行号。

中断后使用相同参数和工作目录续核。工具按批次、URL、算法及摘要复用已经由 HTTPS 下载并核实的响应，复用时重新校验字节。工作目录保留下载证据，独立复验使用新的工作目录。诊断报告中的 `https` 表示当次下载，`httpsCache` 表示本工作目录内的前次验收响应。

可用 `python3 -B -m unittest discover -s nupkg/tests -p test_next_major_symbols.py -v` 运行制包符号回归。

## 映射消费验证

完整十一包核对后，从协调仓取固定模板 Git 对象与现有 `validation/automapper` 程序，使用新缓存对实包执行映射验收。该消费者从同一候选源还原适配器及 Module Zero 配套包，从 nuget.org 还原锁定的独立引擎、Collection 和 SQLite Provider。结果保存在 `mapping/business.json`、`mapping/consumed.json` 及本次命令日志。

```sh
python3 -B nupkg/pack-next-major.py mapping \
  --commit "$candidate_commit" --branch "$candidate_ref" \
  --mapping "$candidate_mapping" --core-baseline "$core_baseline" --output "$candidate_output" \
  --consumer-repo "$coordinator"
```

## 隔离的本地服务补丁

以下命令按原批次的独立检出、工具及输入复验。当前工作树的补丁工具只允许叠加 `src` 和 `test` 下的工程版本。涉及旧构建属性的历史批次必须取回原工具，详见[历史复验](zero-extensions.md#重建)。

`--servicing-input` 专用于未提交的工程版本叠加。它与 `--local-preflight` 互斥，产物禁止发行。Git 提交仅指向原 C# 源码。工程叠加、制包工具及离线源另由批准的输入 SHA-256 绑定。用全新绝对路径，禁止链接。候选一经冻结，任何实物变化都应另起版本。

输入 JSON 的 `version` 为 `10.6.0-preview.1.servicing.20261214.2`。`archive` 指向协调仓归档的 10.6 映射。`inventory` 指向完整 Git 文件清单，键为仓库相对路径，值为改前、改后 SHA-256 数组，`inventorySha256` 固定其文件摘要。基线按固定 Git 树批量读取原始 blob。工作树只叠加已验版本、登记工具及本地禁止发行说明。编译源、测试源与构建输入逐件对账。其他文档和下游脚本的本地差异不参与制备。`tools` 按 `next_major_servicing.TOOLS` 的相对路径记录当前工具摘要，`consumerFiles` 按 `PROBE` 文件名记录协调仓 `validation/automapper` 摘要。`mirror` 是已验公开包的本地平面源，`mirrorHashes` 按小写 nupkg 文件名记录摘要。独立映射库仍使用签后原件。候选映射由 `next_major_servicing.mapping(archive_bytes, version)` 生成，保留原五核心契约基线与独立复用声明。

在本仓执行，事先将下列变量指向已批准输入、独占输出和协调仓。各阶段验收后固定该阶段清单的 SHA-256，分别作为 `core_sha` 和 `modules_sha`，不要从待验目录临时重签。

```sh
servicing_pack() {
  python3 -B nupkg/pack-next-major.py "$@" \
    --commit 311742f31181f4f18630df0d4f2e8d767572b1b8 \
    --branch refs/heads/codex/update-dotnet10-servicing-packages \
    --output "$result" --mapping "$mapping" --core-baseline "$baseline" \
    --consumer-repo "$coordinator" --servicing-input "$input" --input-sha256 "$input_sha"
}
servicing_pack core
servicing_pack modules --previous-sha256 "$core_sha"
servicing_pack mapping --previous-sha256 "$modules_sha"
```

`core/manifest.json` 记录五包，`modules/manifest.json` 覆盖十一包。映射阶段另以空缓存验证四个候选包和两件复用包，保留 `mapping/probe-inputs.json`、`consumed.json` 与 `business.json`。最后按协调仓最小后端说明核对冷消费和负例。
