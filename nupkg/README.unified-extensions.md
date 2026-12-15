# 10.6 统一扩展的本地构建与复验

先取[基础包](README.base.md)和[统一映射适配器](README.adapter.md)的核准输入、实物与独立摘要。选用 .NET SDK 10.0.405。新线仅本地研发，禁止分发。历史组合仍使用[原入口与原锁](zero-extensions.md)。

## 构建顺序

四个可选组件均来自经典仓 `src`。表内包名省略 `Du.`。外部包沿用原标识。

| 工程 | 直接框架依赖 |
| --- | --- |
| Abp.Extension | Abp.AutoMapper、Abp.Zero.Common |
| Abp.Web.Extension | Abp.AspNetCore、Abp.Extension |
| Abp.SqlSugar | Abp、Abp.Extension |
| Abp.Infrastructure | Abp.AspNetCore、Abp.EntityFrameworkCore、Abp.Extension、Abp.SqlSugar |

使用 `DuUnified=true` 调试源码时，四个工程按表使用 ProjectReference。不传统一参数时，Extension 仍引用本仓默认适配器和 Zero.Common 工程。其余三个可选工程依赖原有的 `Du.Abp.Extension [0.1.0-preview.2]`，需要提供该包及配套依赖。要从同一份框架源码调试四个扩展，使用下方统一构建命令。

独立制包指定 `DuUnifiedPack=true`，按版本精确取包。SqlSugar 选择已验证的 SqlSugarCore 5.1.4.216 和 SQLitePCLRaw.bundle_e_sqlite3 3.0.5。Infrastructure 注册控制器时需要宿主启用 AbpAspNetCoreModule 并提供 ASP.NET Core 服务，仅引入 NuGet 依赖不会替宿主配置这些服务。

在仅含批准输入的独立副本中执行，保留仓库布局、构建属性、资源和许可文件。源码副本与制包副本分开，独占 HOME、NuGet 缓存和输出。各版本从已核准的同批清单取值。配置文件清除继承源和回退目录，受控包仅映射到本批离线源。开发时源内只需两件 Du 映射包及外部依赖。制包前把十件基础、适配器和映射两包放入专用源，`feed` 指向该平面源。确认四个新 ID 与版本组合均未占用，制包期间不得改写上游。

```bash
common=(-p:DuUnified=true -p:DuUnifiedFrameworkVersion="$framework"
        -p:DuUnifiedEngineVersion="$engine" -p:DuUnifiedCollectionVersion="$collection"
        -p:DuUnifiedExtensionVersion="$extension" -p:RestoreConfigFile="$config")

# 在源码副本中构建，两个入口覆盖四个扩展。
dotnet build src/Abp.Infrastructure/Abp.Infrastructure.csproj -c Release "${common[@]}"
dotnet build src/Abp.Web.Extension/Abp.Web.Extension.csproj -c Release "${common[@]}"

# 在独立制包副本中逐件执行并核验，前一项合格后才允许下游还原。
# name 依次取 Abp.Extension、Abp.Web.Extension、Abp.SqlSugar、Abp.Infrastructure。
dotnet pack "src/$name/$name.csproj" -c Release "${common[@]}" -p:DuUnifiedPack=true \
  --output "$out/$name"

# 本件通过下述核验后，才将它加入下游源。
test ! -e "$feed/Du.$name.$extension.nupkg" && cp -n "$out/$name/Du.$name.$extension.nupkg" "$feed/"
```

核对有效导入及 Compile、实际还原和依赖闭包、主包与符号包的 nuspec、程序集及严格 API。PDB 必须与输出配对，源码及生成文件全部嵌入并逐件核验。未提交的本地工作树以独立输入清单和嵌入源码定位，禁用外围仓库的 SourceLink。保留第三方声明及 Infrastructure 的 ModuleZeroTemplate.LICENSE。变更实物须换号，重新核查受影响的下游。

## 用实际包复验

分别复制以下各测试工程到无框架源码的独立目录。每个工程从空缓存用 `dotnet restore --configfile "$config"` 传入表中参数，再用同一参数运行 `dotnet test -c Release --no-restore --logger trx` 或 `dotnet build -c Release --no-restore` 后直接执行产物。

| test 下的工程 | 还原、构建与测试参数 | 必验行为 |
| --- | --- | --- |
| Unified.AutoMapper.Tests | `-p:DuUnifiedFrameworkVersion="$framework"` | 6 项。配置、Castle、静态入口、更新、按键集合、SQLite 投影、有限层级及加载上下文 |
| Unified.Hangfire.Tests | `-p:DuUnifiedExtensionVersion="$extension"` | 7 项。同步与异步队列、Cron 和触发、重复启动、计划与锁冲突、真实进程内作业和指标 |
| Zero.Settings.PackageConsumer | `-p:ExtensionVersion="$extension"` | SQLite 设置写入、更新与跨区域读回 |
| FrameworkExtensions.PackageConsumer | `-p:ExtensionVersion="$extension"` | 工作单元连接、事务、超时和回滚，本地化、异常响应和日期绑定 |

核实 TRX 中执行数与通过数，零匹配或跳过不能放行。另从四个独立目录各直接引用一个扩展包启动相应模块，回查每个已加载程序集的路径和摘要。旧写新读与新写旧读只在隔离进程间传递合成数据库和预期值。
