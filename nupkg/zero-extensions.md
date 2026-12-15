# Zero 维护线的五项扩展

10.6 新线从经典仓五个工程构建。先制备[统一映射适配器](README.adapter.md)，再按[四扩展构建与复验](README.unified-extensions.md)使用同源工程或精确包。以下五包脚本仅供历史组合复验。

[重建脚本](#重建)从经典仓和一个固定的私有 Git 对象制备五个本地 `net10.0` 包。只需要能读取该对象的 AbpCore 克隆。不会检出其他分支，也不依赖模板、Utilities 或产品工作树。原 AbpCore 的十二项入口及原有默认版本保持不变。

## 依赖与来源

表中按构建顺序排列。五项之间均使用本批精确版本。包 ID 去掉 `Du.` 即为 DLL 的基本名称，产品适配器例外。

| 包 | 程序集 | 源码与直接框架依赖 |
| --- | --- | --- |
| `Du.Abp.Plastic.AutoMapper` | `Abp.AutoMapper.dll` | [产品项目](../src/Abp.Plastic.AutoMapper/Abp.Plastic.AutoMapper.csproj)链接经典适配器源文件，使用 `Du.Abp [10.5.4]`、官方 AutoMapper 16.2.0 和 AutoMapper.Collection 13.0.0。[来源与许可](../src/Abp.Plastic.AutoMapper/UPSTREAM.md) |
| `Du.Abp.Extension` | `Abp.Extension.dll` | AbpCore `5ebc829677101c51bbac55f7b17aa5a957d00017` 的 `Abp.Extension` 和 `eng/FrameworkExtensionCandidate.props`。使用产品适配器和 `Du.Abp.Zero.Common [10.5.4]` |
| `Du.Abp.Web.Extension` | `Abp.Web.Extension.dll` | [Web 扩展](../src/Abp.Web.Extension/Abp.Web.Extension.csproj)，依赖 Extension 和 `Du.Abp.AspNetCore [10.5.4]` |
| `Du.Abp.SqlSugar` | `Abp.SqlSugar.dll` | [SqlSugar](../src/Abp.SqlSugar/Abp.SqlSugar.csproj)，依赖 Extension 和 `Du.Abp [10.5.4]` |
| `Du.Abp.Infrastructure` | `Abp.Infrastructure.dll` | [Infrastructure](../src/Abp.Infrastructure/Abp.Infrastructure.csproj)，依赖 Extension、SqlSugar、`Du.Abp.AspNetCore [10.5.4]` 和 `Du.Abp.EntityFrameworkCore [10.5.1]` |

上述历史组合的公共映射适配器使用原构造器，产品项目选择带日志工厂的构造器。两者提供同名程序集，一个宿主只加载其中一组。产品包的使用者应核对其所选引擎的使用条件。

模板默认 Source 仍引用 AbpCore 的五个工程。现行制包从经典仓取得产品适配器、Web.Extension、SqlSugar 和 Infrastructure，另从私有仓导出 `Abp.Extension`。五包重建和 z106 试用从表中固定对象导出该扩展，服务补丁按核准清单取其代码。`Abp.Extension` 及依赖它的三个扩展使用本地源。现有公开框架包、公共 14.x 适配器和经典项目的默认构建不需要私有包。

新线使用维护方已确认移交的 [CommonHelper](../src/Abp.Extension/Helpers/CommonHelper.cs)，保留原文件的来源说明。历史取件记录只适用于对应版本。验证 `ISettingsHelper` 和 [SettingService](../src/Abp.Infrastructure/Infrastructure/Settings/SettingService.cs) 时，须覆盖列表和枚举转换，以及在不同区域设置下写入再读回同一个值。

**10.6 本地新线**已把五项可选扩展统一到经典仓 `src`，受控依赖使用同源工程或精确版本的 `Du.*` 包。映射只用 `Abp.AutoMapper`（包名 `Du.Abp.AutoMapper`），保留程序集和公共 API。旧组合仍按原锁恢复。实施条件见发行协调仓 `du.aspnetboilerplate` 的 `docs/maintenance/unified-framework-source.md`。

## 重建

从经典仓根目录运行，使用支持提取过滤器的 Python 3 和本仓 `global.json` 所列 SDK。`abpcore` 指向本地私仓，`run` 指向本次专用的私有目录，`version` 是本批未使用的预发行版本。生产目录需为新路径，五包、模板和另行选装的工具共用同一批号。保留原件，重建请选新路径和新批号。

```sh
umask 077
mkdir -p "$run/tmp" "$run/feed"
export TMPDIR="$run/tmp"
python3 -B nupkg/pack-zero-extensions.py --abpcore "$abpcore" \
  --artifacts "$run/framework" --output "$run/feed" --version "$version" --test
python3 -B nupkg/pack-zero-integrations.py --output "$run/feed"
```

第一条脚本在生产目录复制所需的经典源码和构建属性，从私仓用 Git 归档提取所需文件。选择干净的经典提交，工作树覆盖会反映在 `receipt.json` 的输入 SHA-256 中。生产和消费分别使用独立包缓存，五个候选 ID 只从新建本地目录解析。其余包使用 nuget.org。候选生产验证包 ID、实际依赖、原 DLL 和构建输出。输出目录中若有同名不同内容的文件，将报错并保留原件。

`--test` 在写入目标包源前执行以下验证。

- [FrameworkExtensions.PackageConsumer](../test/FrameworkExtensions.PackageConsumer/Program.cs) 仅引用 Web.Extension 与 Infrastructure 两个顶层包，验证 SqlSugar 事务、写入、超时、回滚、内嵌资源、日期绑定与异常 JSON。对照还原图、包源、五个归档与消费目录的 DLL。
- [Zero.Settings.PackageConsumer](../test/Zero.Settings.PackageConsumer/Program.cs) 使用内存 SQLite 和真实 SettingService，在法语区域写入，在英语区域读回。覆盖三类列表、枚举、缺失值、无效输入、JSON 对象与持久化更新。
- 从同一私有对象提取 `Abp.AutoMapper.Compatibility.Tests`、`Abp.Extension.Hangfire.Tests`，仅对本次导出把工程引用换成五包中的精确引用，在 .NET 10 上复跑原测试，结果见 `results/*.trx`。

第二条脚本使用 `4ee958b9747dbff17030aa470a15750d5b513d2c` 的八个集成工程，保留 `0.1.0-preview.2` 和原 `net9.0` 资产。两条命令只写本地目录。校验完成前不要将本地包当作公开发行。

## 2026-12-12 本机验收

输入为经典仓 `adc9e9597e375ddfaa955cc31de334c441b522b4` 及本次产品项目、构造器选择和测试覆盖。原始五工程对照为 AbpCore `8b8cef1ba7cbb37f6e648e1d95be82a0a435cad1`。从独立 Git 归档取件，未使用并行的 10.6 预发布改动、原产品检出或原产品包缓存。环境为 macOS ARM64、SDK 10.0.405、运行时 10.0.16。

- 首批 `0.2.0-preview.zero1` 的五包和八个集成包均通过归档核对。五包消费者从独立空缓存还原 97 个包，无源码引用、Utilities 或模板依赖。回执 `framework/receipt.json` 关联首次构建输入、包和 DLL 的摘要，重建产物另存。原五工程与五包分别通过两种消费者验证。
- 原五工程与包中相应 DLL 的 ApiCompat 10.0.100 严格比较（含参数名）均未报中断性差异。SqlSugar 和 Infrastructure 两侧均有 Oracle 可选引用解析警告，实际数据库验证限 SQLite。公共适配器源码测试通过 16/16，产品适配测试 2/2，Hangfire 回归 9/9。
- 协调仓 `validation/automapper` 使用固定免费模板 `2e9536872673a7ff1986a19e798c51684d16afe5` 的五个用户及角色源文件。分别以 `Du.Abp.AutoMapper 10.5.4`（公共 14.0.1 / 11.0.1）和本批产品适配器（16.2.0 / 13.0.0）配合 `Du.Abp.ZeroCore 10.5.4`、EF SQLite 10.0.15。两侧均通过模块启动、已有用户更新、按键集合增删改和 SQLite 查询取列及物化验证。探针副本需把工程的默认目标明确改为 `net10.0`，仅在构建命令中传入目标会使还原仍按 net9.0 报 NU1202。

## Zero 10.6 隔离试用

仅试用时改用 [pack-zero-trial.py](pack-zero-trial.py)。该入口从经典仓 `d557e85701b4570b96ac25cd262fb4a79ea5beb9` 和上表 AbpCore 对象独立导出。经典源码与调用脚本分列摘要。SDK 固定 10.0.405。使用新目录、独享 HOME、CLI、临时目录和 NuGet 缓存，先设好以下参数。

- `mirror` 是受控的平铺本机镜像，只放普通 nupkg。包含脚本 SIGNED 所列 10 个签后框架原件及观测制包、测试所需的官方第三方依赖。禁止公共映射适配器、历史框架或私包混入。调用前核实第三方来源。十三包的第三方依赖从 nuget.org 还原，私有 ID 精确映射到本轮 du，公开框架限定到镜像。观测制包只使用镜像。
- `abpcore` 是具有固定对象的本机仓。每次另取未使用的 `0.2.0-preview.z106.N`，N 是从 1 开始的整数。首批使用 1，重制须增加序号，并更换 `run`、缓存与后续六层版本。保留失败原件。

```sh
umask 077
python3 -B nupkg/pack-zero-trial.py --abpcore "$abpcore" --source "$mirror" \
  --artifacts "$run" --version "$version"
python3 -B -m unittest discover -s nupkg/tests -p 'test_zero_trial.py' -v
```

八集成在导出中转换工程引用并使用 net10.0。五扩展、两观测精确指向 `[10.6.0-preview.1]`，私包之间精确锁本批。私仓只改导出的 FrameworkExtensionCandidate.props 中 Abp.Extension 的 Zero.Common 一处，原文件摘要或匹配数量不符即拒绝。依赖、工具、导出摘要和差异见 inputs.json、inputs.diff。两观测另含各自同批的 inputs.json，完整符号与模块记录留在 observations。脚本复跑两种扩展消费者、固定映射及 Hangfire 测试与观测三组合的源码和包测试。

仅在命令成功、receipt.json 及其独立保存的摘要、15 件 du 目录逐项通过复核后供模板复制。回执 packages 的键是去掉 Du. 的包 ID，每项含 file、sha256、asset、assetSha256、dependencies。制包镜像不用于正式冷还原。此入口不写源码锁，不分发包。

## 服务补丁的十五件本地模式

仅在隔离的本地制备窗口使用，不得发布。上文五件旧模式、`pack-zero-trial.py` 的 z106 路径及独立观测入口保留原输入。新模式需要同时给出 `--servicing-input` 与独立核准的 `--input-sha256`。使用无链接的绝对路径、未占用的本地批号、全新空目录和隔离的 HOME、临时目录、NuGet 与 CLI 缓存。

```sh
python3 -B nupkg/pack-zero-trial.py \
  --source "$third_party_mirror" --abpcore "$private_clone" \
  --artifacts "$new_directory" --version "$version" \
  --servicing-input "$approved_input" --input-sha256 "$approved_sha256"
```

版本格式为 `0.2.0-preview.svc.YYYYMMDD.N`。私下交接输入 JSON，禁止将输入原件加入公开仓库。字段如下。

| 字段 | 用途 |
| --- | --- |
| version | 与命令行一致的候选版本 |
| framework、frameworkSha256 | 已批准十一包清单与 SHA-256，同时核实独立复用件和符号。清单的 source 绑定工程版本清单、工具与导出摘要 |
| classic | 十一包使用的完整经典工程版本清单路径 |
| private、privateSha256、historical | 当前扩展的 Git 基线和受控属性清单、其 SHA-256 及对应历史规则对照文件路径。旧提交只提供已验候选导入规则，扩展代码取当前核准基线 |
| tools | 按 zero_servicing.TOOLS 的文件名登记工具 SHA-256 |
| mirrorHashes | 按平面第三方镜像实际文件名登记 SHA-256。不得混入受管框架或私有件。产品适配器沿用 AutoMapper 16 与 Collection 13，不引入公共适配器 |

顺序为八个集成、五个扩展和两个观测件。逐角色计算精确闭包，框架件、本批前序件、第三方包各有独立来源。每个角色用新缓存还原，核对实际来源和归档字节。观察 `inputs.json`、`inputs.diff`、`commands.jsonl`、`stages/<角色>/archives.json` 和 `project.assets.json`。扩展包括两个独立消费者、映射和 Hangfire 测试。观测按 OpenTelemetry、Serilog、Both 分别跑工程与包消费，实包还查加载摘要。慢接收器会按既有用例输出刷新超时，须同时核对后续释放断言。

成功后 `receipt.json` 记录十五件与各阶段实际子集。完成 API 对照、Dapper、历史复核和下游角色差异核验后才能将实物纳入新冻结清单。已冻结的包不能同号替换。完整模板的数据库、启动与业务回归由对应验收窗口独立完成。
