# 10.6 单目标框架的构建与测试

在框架候选提交的干净副本中，从仓库根目录执行。用 [global.json](../global.json) 固定的 .NET SDK `10.0.405`，核对 `Microsoft.NETCore.App` 和 `Microsoft.AspNetCore.App` 均为 `10.0.16`。在 Windows 上使用 PowerShell，按本机架构安装 SDK。远程工作流使用 Windows x64，独立 Windows ARM64 来宾的回执只覆盖相应的系统和架构。

```powershell
git rev-parse HEAD 'HEAD^{tree}'
dotnet --info
dotnet --list-runtimes
$root = Join-Path ([System.IO.Path]::GetTempPath()) ([guid]::NewGuid().ToString())
$env:NUGET_PACKAGES = Join-Path $root 'packages'
$env:NUGET_HTTP_CACHE_PATH = Join-Path $root 'http'
dotnet restore Abp.sln -p:Configuration=Release -p:GeneratePackageOnBuild=false
dotnet build Abp.sln -c Release --no-restore -p:GeneratePackageOnBuild=false
$httpProxy = $env:HTTP_PROXY
$noProxy = $env:NO_PROXY
try {
    $env:HTTP_PROXY = 'http://127.0.0.1:9'
    $env:NO_PROXY = '127.0.0.1,localhost,::1'
    dotnet test Abp.sln -c Release --no-build --no-restore -p:GeneratePackageOnBuild=false --logger "trx;LogFilePrefix=results" --verbosity normal
    if ($LASTEXITCODE -ne 0) { throw "整解测试失败，退出码 $LASTEXITCODE" }
} finally {
    $env:HTTP_PROXY = $httpProxy
    $env:NO_PROXY = $noProxy
}
```

Windows 来宾的自动代理可能使两项 Webhook 回环用例先收到代理拒绝。上面的设置仅在整解测试期间生效，明确要求直接访问本机回环地址。端口 9 用作不可用的测试代理，不需要启动代理服务。还原、构建及实际应用均不使用这组环境变量。

逐步检查退出码，失败时保留当前日志并停止。保留每个测试项目的 `TestResults/*.trx`。按 `UnitTestResult` 的完整名称、参数、出现次数和结果比较，单独核对 `NotExecuted` 与原因。历史核心的两项跳过涉及 Castle Unicode 注册和资源本地化，Demo 的五项涉及 OData。`Abp.MailKit.Tests` 的四个 Fact 均已注释，零项不能计入通过。核对 EF Core 查询过滤、软删除与租户隔离。下列 Module Zero 过滤器应命中四项并全部通过。

```powershell
dotnet test test/Abp.ZeroCore.Tests/Abp.ZeroCore.Tests.csproj -c Release --no-build --no-restore -p:GeneratePackageOnBuild=false --filter 'FullyQualifiedName~Abp.Zero.EFPlus.AbpEntityFrameworkCoreBulkRepositoryExtensions_Tests&FullyQualifiedName~BatchUpdate' --logger "trx;LogFileName=bulk-update.trx"
```

解外项目需要单独验收。

```powershell
$name = 'Abp.ZeroCore.IdentityServer4.vNext.EntityFrameworkCore'
$project = "src/$name/$name.csproj"
dotnet restore $project -p:Configuration=Release -p:GeneratePackageOnBuild=false
dotnet build $project -c Release --no-restore -p:GeneratePackageOnBuild=false
```

[Windows 工作流](../.github/workflows/build-and-test.yml) 直接求值五个核心的目标和输出路径，保存实际 `net10.0` DLL 摘要。独立的 `Abp.Web.Resources` 保留原目标，由还原提供引用包。普通源码仍使用 `Abp` / `Abp.*` 身份。生成 `Du.*` 维护包时使用[候选制包入口](../nupkg/README.next-major.md)。复跑 10.5.x 双目标发行线时，从相应历史提交单独检出，使用该提交的 SDK、运行时、构建与制包说明。

## Windows x64 的 PR 回读

向维护仓库的 `dev` 分支提交包含工作流匹配路径的 PR。下载该次作业的 `windows-release-<attempt>` 工件，检查 `input.log` 的 PR 头、实际检出 SHA、树、运行号、尝试号及 `Windows/X64`。PR 检出的合并测试提交可与分支头不同。用 `git rev-parse '<提交>^{tree}'` 对照被测树和实际合入树，有差异时先复验受影响部分。制包始终绑定最终生产提交。

核对 `restore.log`、`build.log`、`test.log` 和作业各步骤退出状态。按 `assemblies.log` 核实五份核心 DLL 的项目、目标及 SHA-256。逐项目对照 TRX 中的实际用例和跳过原因，记录零用例项目及差异。重跑时按尝试号保留各次结果，避免把旧工件算进新一次运行。
