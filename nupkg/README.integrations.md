# 10.6 集成和观测的本地交接

从[已验基础子集](README.base.md)制备八个集成包和两个观测包。无映射、私有组件、模板或产品输入。使用 `net10.0`、SDK 10.0.405、运行时 10.0.16、Python 3.11 以上。只供本地验证，禁止分发。历史试用和服务补丁保留原工具、版本与完整锁。

宿主使用本批的 `Du.Abp.HangFire.AspNetCore`。集成测试需要作业激活器或测试基类时，另按[经典 HangFire 与 TestBase](README.test-support.md)选包。两种 HangFire 有同名类型，应在不同入口消费。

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
- `tools` 在基础批四个工具的路径和摘要之外加入 `nupkg/pack_integrations.py`、`nupkg/integrations.targets`。只取固定 Git 提交的生产文件。明确选择 Du 制包时，导出副本由专用 targets 绑定内部边。普通工程及已有 Source、Original、Du 模式不变。
- `projects` 改为表中十件，按完整包 ID 提供 `dependencies`、`external`、`assets`，内部版本均用方括号精确约束。另提供同目标已核程序集的 `assembly` 对象（name、version、culture、publicKeyToken）及 `rootNamespace`。外部声明取对应 nuspec，实际资产含制包工具，`archives` 只含外部资产的归档摘要，平面离线源不得夹带框架包。

## 执行与复验

在经典仓根目录执行。所有路径均为无链接绝对路径。使用独立 HOME、临时目录和 NuGet 缓存，输出目录需在仓库和离线源之外且尚不存在。

```sh
python3 -B nupkg/pack_integrations.py --input "$plan" --input-sha256 "$approved_sha" \
  --base "$base_manifest" --mirror "$mirror" --output "$out"
python3 -B -m unittest discover -s nupkg/tests -p 'test_pack_integrations.py' -v
```

失败时保留目录，按 `base/commands.jsonl` 和 `base/logs` 定位。成功以进程退出 0 和 `base/manifest.json` 两者为准。检查 `feed`、`symbols` 中十对归档，逐件核 `base/staging` 的还原图和符号检查。上游副本另在 `upstream`。八件集成使用仓库许可。观测包的 LICENSE.md 逐字取自原 TERMS.txt，保留原文件及 inputs.json。

下游仅接收已独立复核的逐件锁与实物。冻结前逐件对同目标旧实物执行严格 API 与程序集检查，按单根从独立空缓存还原并核实载 DLL。按原 Observability.Tests 分别跑 OpenTelemetry、Serilog 和 Both，工程与实包分开，核单装不引入另一模块。用缺包、错源、依赖和摘要漂移做反例。制包成功只证明相应生产链，完整模板及运行环境另验。
