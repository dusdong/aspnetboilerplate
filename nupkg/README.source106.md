# 10.6 稳定依赖源码验证

仅限 SDK 10.0.405 的隔离研发。保持普通构建、原研究线和已发预览行为。这里不制包。沿用 [Mit14 目标](README.integrations.md)，在工程声明之后显式导入 [source106.targets](source106.targets)，观测依赖指向同树框架。

| 选项 | 查询 / 清洗 | 作业追踪 |
| --- | --- | --- |
| 不传 Du106Dependencies，显式导入上述文件 | 1.8.1 / 11.0.90 | 原 Mit14 自动插桩 |
| Stable | 1.8.2 / 11.0.103 | 不引入 Hangfire 插桩或其专用依赖。独立作业模块仍引入 Hangfire.Core，作业可执行，无自动作业跨度 |
| HangfirePreview | 1.8.2 / 11.0.103 | 选择 OpenTelemetry.Instrumentation.Hangfire 1.22.0-beta.1 和 Hangfire.Core 1.8.25，保留自动作业跨度 |

依赖自动作业追踪的宿主继续沿用原入口，或先在隔离环境验证 HangfirePreview。不要把已有的预览包当作 Stable。两条新路径均随 HtmlSanitizer 提升 AngleSharp 和 AngleSharp.Css 的传递下限至 1.11.3、1.6.1，无额外直接锁。若要回退，改用未经叠加的原始导出和新输出目录，移除选项并重新还原。历史批按原提交、工具及版本复验。

## 独立复跑

在无 .git、bin、obj 的经典仓完整导出根执行。用独立 HOME、临时目录和 NuGet 缓存，指定仅含 nuget.org 的 NuGet.Config 绝对路径和新的绝对输出目录。原 Mit14 用未叠加副本，两个新选项用另一个独立副本。以下示例使用 Bash。

```bash
set -eu
mode=Stable  # Original、Stable 或 HangfirePreview
args=(-p:DuUnified=true -p:DuUnifiedMapperLine=Mit14
      "-p:CustomAfterMicrosoftCommonTargets=$PWD/nupkg/source106.targets"
      "-p:RestoreConfigFile=$config" -p:NuGetAuditMode=all)
if [[ "$mode" != Original ]]; then
  test ! -e .git
  GIT_CEILING_DIRECTORIES="$(dirname "$PWD")" git apply --no-index nupkg/source106-hangfire.patch
  args+=("-p:Du106Dependencies=$mode")
fi
dotnet build test/Source106.Tests/Source106.Tests.csproj -c Release --artifacts-path "$out" "${args[@]}"
python3 -B test/Source106.Tests/verify.py "$mode" "$out"
for modules in OpenTelemetry Serilog Both; do
  dotnet build test/Observability.Tests/Observability.Tests.csproj -c Release \
    --artifacts-path "$out-$modules" "-p:Modules=$modules" "${args[@]}"
  dotnet "$out-$modules/bin/Observability.Tests/release/Observability.Tests.dll"
done
```

新选项必须配合显式导入和[最小补丁](source106-hangfire.patch)。入口校验源码摘要，避免未叠加时误用旧依赖。原 Setup.cs 不变，待后续正式采用时另行同步源码和受影响的输入清单。

组合验证运行框架 CRUD 排序、分页、真实 EF Core SQL Server 翻译（不连接数据库）、HTML 清洗、内存作业及回环 OTLP/HTTP 接收。分别检查三信号与关闭时本地日志。单装测试需另核 assets 与 deps，确认没有另一观测模块，Stable 无 beta 及残留插桩。不同模式不要共享输出。
