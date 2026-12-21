# 10.6 集成和观测的本地交接

从[已验基础子集](README.base.md)制备八个集成包和两个观测包。无映射、私有组件、模板或产品输入。使用 `net10.0`、SDK 10.0.405、运行时 10.0.16、Python 3.11 以上。默认预验只供本地验证，禁止分发。历史试用和服务补丁保留原工具、版本与完整锁。

宿主使用本批的 `Du.Abp.HangFire.AspNetCore`。集成测试需要作业激活器或测试基类时，另按[经典 HangFire 与 TestBase](README.test-support.md)选包。两种 HangFire 有同名类型，应在不同入口消费。

## 公司内部生产候选

沿用[基础批用途约定](README.base.md#公司内部生产候选)。同日 Mit14 计划另设 `"purpose": "internal-production"`，从 `integration_inputs(commit, "internal-production")` 核批，给制备命令增加 `--purpose internal-production`。基础交接清单的 `source.purpose` 和集成输出清单顶层 `purpose` 必须一致。旧预验入口保持两处用途均缺省。

八件集成保留仓库许可。仅两观测的内部批核入 [TERMS.internal-production.txt](TERMS.internal-production.txt)，在隔离导出副本中将同一份文本分别写入 LICENSE.md 与 TERMS.txt。核对两处字节、inputs.json 的用途和输入摘要、主包说明与主符号两份 nuspec。预验仍读取原 TERMS.txt。

## 逐项锁定输入

下表的内部边均省略 `Du.`。除 ZeroCore.OpenIddict 来自本批，其余父包取基础批。后续适配器及其他扩展可单独交接各自锁，不需为它们重做本批。

| 包 | 内部直接依赖 |
| --- | --- |
| Abp.ZeroCore.OpenIddict | Abp.ZeroCore |
| Abp.ZeroCore.OpenIddict.EntityFrameworkCore | Abp.Zero.Common、Abp.ZeroCore.EntityFrameworkCore、Abp.ZeroCore.OpenIddict |
| Abp.AspNetCore.OpenIddict | Abp.AspNetCore、Abp.ZeroCore、Abp.ZeroCore.OpenIddict |
| Abp.MailKit、Abp.HangFire.AspNetCore、Abp.RedisCache | 各取 Abp |
| Abp.Zero.Ldap | Abp.Zero.Common |
| Abp.HtmlSanitizer | Abp、Abp.AspNetCore |
| Abp.OpenTelemetry | Abp |
| Abp.Serilog | Abp.AspNetCore |

先在本地账目核对版本未占用。每批独占新目录，变更实物或工具必须换号。调用前独立核对入口、依赖脚本和两份清单摘要。上游为基础批的交接清单，保留 `source`、`version` 和十项 `packages`，归档相对该清单定位，每项需有版本、全部依赖表达式、主包与 DLL 的路径和 SHA-256。交接时另核符号。

本批输入为已批准的 UTF-8 JSON，字段沿用基础输入契约，做以下调整。

- `commit`、`tree`、`branch` 与基础批相同。`version` 取未占用的 `0.2.0-preview.unified.YYYYMMDD.N`，N 从 1 起。以 `baseSha256` 绑定上述交接清单，取代五核心基线字段。
- `tools` 在基础批四个工具的路径和摘要之外加入 `nupkg/pack_integrations.py`、`nupkg/integrations.targets`。历史计划只取固定 Git 提交的生产文件。明确选择 Du 制包时，导出副本由专用 targets 绑定内部边。普通工程及已有 Source、Original、Du 模式不变。
- `projects` 改为表中十件，按完整包 ID 提供 `dependencies`、`external`、`assets`，内部版本均用方括号精确约束。另提供同目标已核程序集的 `assembly` 对象（name、version、culture、publicKeyToken）及 `rootNamespace`。外部声明取对应 nuspec，实际资产含制包工具，`archives` 只含外部资产的归档摘要，平面离线源不得夹带框架包。

## 显式选择 Mit14

沿用上述十件及内部直接边。先独立核对已验基础批的清单、主包、符号包和实际源码输入。Mit14 计划另需下列字段。

- `mapperLine` 为 `Mit14`，`tools` 增加 [nupkg/integrations.mit14.targets](integrations.mit14.targets) 的 SHA-256。基础清单使用已核工作树模式，提交只作基点。
- `worktree` 取经典仓根执行下列命令的 JSON 结果。逐件核准 `files` 和相对基点的 `changes` 后写入计划，再独立冻结计划摘要。工具摘要另列。制包前后均核准实际输入，调试符号嵌入源码，不把本地改动映射到远程提交。

```sh
PYTHONPATH=nupkg python3 -B -c 'import json, pack_integrations as p; print(json.dumps(p.integration_inputs(p.pack.git("rev-parse", "HEAD")), sort_keys=True))'
```

制包由入口导入 [integrations.targets](integrations.targets)，以 `IntegrationBaseVersion` 锁基础包、`DuNextMajorVersion` 锁同批内部包。独立源码入口须在工程声明之后导入同一份已核的 `integrations.mit14.targets`，设置 `DuUnified=true`、`DuUnifiedMapperLine=Mit14`，并按统一源码组合传入框架与映射版本。源码入口负责把观测两个工程在 `ObservabilityLine=Source` 下声明的 Abp.AspNetCore、Abp 包分别替换为同树工程引用。源码端不要导入制包用的 `integrations.targets`。纯包消费者不设置上述统一属性，不导入这两个文件。普通构建和未选 Mit14 的 16/13 本地研究入口沿用原依赖，历史制包用原提交和原工具。

例如在源码入口已有的工程引用替换之后导入，`ClassicRoot` 指向经典仓源码副本根目录。

```xml
<Import Project="$(ClassicRoot)/nupkg/integrations.mit14.targets"
        Condition="'$(DuUnified)' == 'true' and '$(DuUnifiedMapperLine)' == 'Mit14'" />
```

### 版本与兼容

2026-12-21 按 [NuGet 版本索引](https://api.nuget.org/v3/index.json)和归档内 net10.0 资产核对。各包生效的外部依赖以工程求值后的 PackageReference 和制包后的 nuspec 为准。

- OpenIddict 三件升至 7.10.1，Hangfire.AspNetCore 1.8.25，StackExchange.Redis 3.6.0，HtmlSanitizer 11.0.90，目录服务两件 11.0.1。MailKit 与 MimeKit 采用 4.18.2。5.1.1 的发送调用在现有工程触发 CS1503，且公开方法 `EmailExtensions.ToMimeMessage` 所用类型从 MimeKit.dll 移至 MimeKit.Core.dll。原调用方换为该拆分组合会找不到原程序集。
- 两件观测均用 Microsoft.Data.SqlClient 8.0.0。Serilog 4.4.2 及相关接收器按专用 targets 选版。EF Core 11.0.1 仅有 net11.0，保留 10.0.16。OpenTelemetry 采用 1.22.0，[Hangfire 插件](https://api.nuget.org/v3-flatcontainer/opentelemetry.instrumentation.hangfire/index.json)无稳定版，延续原预览依赖并升至 1.22.0-beta.1，明确引用 Hangfire.Core 1.8.25。
- Microsoft.IdentityModel.Tokens 8.23.0 与 Microsoft.Data.SqlClient 8.0.0 分别可解析到 Microsoft.Bcl.Cryptography 10.0.2 与 10.0.15，均命中 [GHSA-jhxf-6qff-p2jg](https://github.com/advisories/GHSA-jhxf-6qff-p2jg)。ZeroCore.OpenIddict 与两件观测在包内将下限升至 11.0.1，两个 OpenIddict 消费者沿内部边继承。纯消费源还须按实包单根重新核准外部归档。制包时 Microsoft.AspNetCore.App 可裁剪部分依赖，例如 System.Threading.RateLimiting 10.0.15，仅复用制包离线源会导致部分独立还原失败。Redis 单根还需要 System.IO.Hashing 10.0.16，仅提供制包工具使用的 11.0.1 会触发 NU1603。

## 执行与复验

在经典仓根目录执行。所有路径均为无链接绝对路径。使用独立 HOME、临时目录和 NuGet 缓存，输出目录需在仓库和离线源之外且尚不存在。

```sh
python3 -B nupkg/pack_integrations.py --input "$plan" --input-sha256 "$approved_sha" \
  --base "$base_manifest" --mirror "$mirror" --output "$out"
python3 -B -m unittest discover -s nupkg/tests -p 'test_pack_integrations.py' -v
```

失败时保留目录，按 `base/commands.jsonl` 和 `base/logs` 定位。成功以进程退出 0 和 `base/manifest.json` 两者为准。检查 `feed`、`symbols` 中十对归档，逐件核 `base/staging` 的还原图和符号检查。上游副本另在 `upstream`。八件集成使用仓库许可。预验观测包的 LICENSE.md 逐字取自原 TERMS.txt，保留原文件及 inputs.json。

下游仅接收已独立复核的逐件锁与实物。冻结前逐件对同目标旧实物执行严格 API 与程序集检查，按单根从独立空缓存还原并核实载 DLL。按原 Observability.Tests 分别跑 OpenTelemetry、Serilog 和 Both，工程与实包分开，核单装不引入另一模块。用缺包、错源、依赖和摘要漂移做反例。制包成功只证明相应生产链，完整模板及运行环境另验。
