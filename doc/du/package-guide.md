# 选包、构建与实包验证

[文档导航](../README.md) · [新增库](added-libraries.md) · [原库变更](framework-changes.md)

先确定部署或试用的版本组合，再选直接引用。项目目录、NuGet ID 和程序集名各有用途。例如 `src/Abp.Dapper` 是工程目录，`Du.Abp.Dapper` 是包名，`Abp.Dapper.dll` 是运行时加载的文件。

## 选择适用的组合

| 使用场景 | 对应输入 | 操作入口 |
| --- | --- | --- |
| 已部署的经典应用 | 稳定组合 `v10.5.4`，各包分别锁定版本 | [稳定版安装与回切](https://github.com/dusdong/du.aspnetboilerplate/blob/main/docs/maintenance/r5-public-install.md) |
| 公开预览试用 | `10.6.0-preview.1` 的 11 个框架包，仅 `net10.0` | [公开预览说明](https://github.com/dusdong/du.aspnetboilerplate/releases/tag/v10.6.0-preview.1)及下方示例 |
| 调试本分支的框架代码 | [Abp.sln](../../Abp.sln) 的默认工程引用和 [global.json](../../global.json) 固定的 SDK | [首页命令](../../README.zh-CN.md#从源码构建) · [完整测试](../next-major-build.md) |
| 验证扩展、统一映射或新仓储 | 本地精确版本、同批依赖清单及离线包源 | [按组件验证](#按组件验证) |
| 复核历史组合 | 该次发布或试验的提交和锁定输入 | [历史五件扩展](../../nupkg/zero-extensions.md) · [历史观测组合](../../nupkg/observability.md) |

**不要把本地候选的包名套用到公开预览版本。** 例如，公开预览的 11 个框架包中没有 `Du.Abp.Dapper`。该仓储的本地版本来自 [dapper.props](../../nupkg/dapper.props)，对框架、扩展及独立映射的精确依赖见[项目文件](../../src/Abp.Dapper/Abp.Dapper.csproj)。

## 试用公开预览

下面用一个最小类库确认 ASP.NET Core 与 EF Core 的依赖组合。示例只验证引用和还原，不会启动 Web 服务或创建数据库。将它保存到独立目录中的 `Preview.csproj`。

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
  </PropertyGroup>
  <ItemGroup>
    <FrameworkReference Include="Microsoft.AspNetCore.App" />
    <PackageReference Include="Du.Abp.AspNetCore" Version="[10.6.0-preview.1]" />
    <PackageReference Include="Du.Abp.EntityFrameworkCore" Version="[10.6.0-preview.1]" />
  </ItemGroup>
</Project>
```

```sh
dotnet restore --source https://api.nuget.org/v3/index.json
dotnet build -c Release --no-restore
dotnet list Preview.csproj package --include-transitive --no-restore
```

查看输出中的 `Du.*` 条目。这个示例应解析出两项直接引用和三项传递引用，后者为 `Du.Abp`、`Du.Abp.Web.Common`、`Du.Abp.EntityFramework.Common`，五项均为 `10.6.0-preview.1`。

### 公开预览的 11 个框架包

| 职责 | 包 ID |
| --- | --- |
| 核心 | `Du.Abp` |
| Web 与实时通信 | `Du.Abp.Web.Common`、`Du.Abp.AspNetCore`、`Du.Abp.AspNetCore.SignalR` |
| EF Core | `Du.Abp.EntityFramework.Common`、`Du.Abp.EntityFrameworkCore` |
| Module Zero | `Du.Abp.Zero.Common`、`Du.Abp.ZeroCore`、`Du.Abp.ZeroCore.EntityFrameworkCore` |
| 映射与日志适配 | `Du.Abp.AutoMapper`、`Du.Abp.Castle.Log4Net` |

映射引擎 `Du.AutoMapper` 和集合包 `Du.AutoMapper.Collection` 单独维护。精确依赖与各包的稳定回切版本见[公开安装与核验](https://github.com/dusdong/du.aspnetboilerplate/blob/main/docs/maintenance/framework-10.6-preview-public.md)。

## 按组件验证

默认解决方案包括 `Abp.Extension`、`Abp.Dapper` 和 `DapperExtensions`。完整解决方案构建成功后，仍要单独验证下表列出的可选工程和实包消费者。制包前确认工具要求的 SDK、清单、专用包源和新输出目录。

| 验证目标 | 构建说明 | 代表性检查 |
| --- | --- | --- |
| 十个基础包 | [基础包](../../nupkg/README.base.md) | 核心、Web、EF、Zero、SignalR、Log4Net 依赖，不含映射适配器 |
| 统一映射适配器 | [适配器](../../nupkg/README.adapter.md) | [容器解析、集合更新与查询投影](../../test/Unified.AutoMapper.Tests/) |
| Extension、Web.Extension、SqlSugar、Infrastructure | [四项扩展](../../nupkg/README.unified-extensions.md) | [设置](../../test/Zero.Settings.PackageConsumer/)、[任务](../../test/Unified.Hangfire.Tests/)、[连接与 MVC](../../test/FrameworkExtensions.PackageConsumer/) |
| OpenIddict、MailKit、HangFire.AspNetCore、RedisCache、Zero.Ldap、HtmlSanitizer | [八个集成包的依赖表](../../nupkg/README.integrations.md) | OpenIddict 分为 ZeroCore、EF Core 存储和 ASP.NET Core 三个包，按应用实际使用的层选择 |
| Serilog 与 OpenTelemetry | [统一制包](../../nupkg/README.integrations.md) · [日志配置与 OTLP 验证](../../nupkg/observability.md#本地-serilog) | [独立测试](../../test/Observability.Tests/)及[回环接收端](../../test/Observability.Receiver/) |
| 经典 HangFire 和 TestBase | [测试支持包](../../nupkg/README.test-support.md) | [作业激活和测试会话](../../test/Unified.TestSupport.PackageConsumer/) |
| DapperExtensions 和 Abp.Dapper | [两包构建](../../src/Abp.Dapper/README.md#构建与验证) | [实包仓储测试](../../test/Dapper.Package.Tests/)和[独立消费程序](../../test/Dapper.Package/) |

**按依赖选择构建顺序。** 本地统一制包先准备基础包。映射适配器另需匹配的引擎和集合包。四项扩展从 Extension 开始，Infrastructure 还需要 SqlSugar。仓储依赖 Extension 和独立的 DapperExtensions，先制备独立映射再制备仓储。集成与观测包可以从自己的基础依赖开始。

- `DuUnified=true` 选择统一构建，搭配具体工程要求的版本参数。统一制包还需要 `DuUnifiedPack=true`。历史批次须使用当时锁定的提交、制包工具和输入。
- Dapper 两个工程使用 `DuDapperPack=true`，还原和制包保持同一组参数。旧试制开关 `DuDapperCandidate` 已停用。
- 只想调试默认源码，可直接使用首页命令。要复验正式预览，请使用[当时的候选制包说明](../../nupkg/README.next-major.md)和对应提交。

## 替换依赖时检查什么

1. 保存原项目文件、中央版本文件、锁文件及可回退的发布物。记录当前的直接和传递依赖。采用中央版本管理时，在生效的 `Directory.Packages.props` 中指定版本。
2. 删除重复的官方包、项目引用和裸 DLL 引用。尤其注意 `Abp.AutoMapper.dll` 与 `Abp.Dapper.dll` 的来源。需要独立映射 API 的应用遵循[两包选择](added-libraries.md#独立-dapper-映射)。
3. 在独立目录用匹配的包源和空缓存还原。核对 `obj/project.assets.json`、输出目录和运行时实际加载的程序集。实包验证工程应独立于框架源码，避免项目引用掩盖缺包。
4. 按[原库变更](framework-changes.md)验证应用真实路径。升级涉及数据库时，在隔离库验证 Migrator、宿主、租户隔离和回切。恢复时连同依赖、运行时及配置一起切回。
