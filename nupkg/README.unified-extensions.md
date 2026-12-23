# 10.6 统一扩展的本地构建与复验

先取[基础包](README.base.md)和[统一映射适配器](README.adapter.md)的核准输入、实物与独立摘要。选用 .NET SDK 10.0.405。默认预验仅本地研发，禁止分发。历史组合仍使用[原入口与原锁](zero-extensions.md)。

## 公司内部生产候选

按[基础批用途约定](README.base.md#公司内部生产候选)独立锁定新批，先核准父包、集合的内部用途和签后引擎原件。将 [README.internal-production.md](README.internal-production.md) 及本目录统一扩展 props 的实际字节纳入输入清单。只在 Mit14 制包命令（包括制包还原、构建）同时指定 `-p:DuUnifiedPack=true -p:DuUnifiedPurpose=internal-production`，源码调试不传用途。省略用途仍走本地预验。

检查两种归档的 nuspec 用途、主包 README.md 及原有组件说明（有此文件时保存为 COMPONENT.md）。保留 LICENSE.md、原通知及 Infrastructure 的 licenses/ModuleZeroTemplate.LICENSE。不因采用此流程改变所附许可。

## 构建顺序

四个可选组件均来自经典仓 `src`。表内包名省略 `Du.`。外部包沿用原标识。

| 工程 | 直接框架依赖 |
| --- | --- |
| Abp.Extension | Abp.AutoMapper、Abp.Zero.Common |
| Abp.Web.Extension | Abp.AspNetCore、Abp.Extension |
| Abp.SqlSugar | Abp、Abp.Extension |
| Abp.Infrastructure | Abp.AspNetCore、Abp.EntityFrameworkCore、Abp.Extension、Abp.SqlSugar |

使用 `DuUnified=true` 调试源码时，四个工程按表使用 ProjectReference。不传统一参数时，Extension 仍引用本仓默认适配器和 Zero.Common 工程。其余三个可选工程依赖原有的 `Du.Abp.Extension [0.1.0-preview.2]`，需要提供该包及配套依赖。要从同一份框架源码调试四个扩展，使用下方统一构建命令。

新线显式传 `DuUnifiedMapperLine=Mit14`，使用签后 Du.AutoMapper 14.0.2、同日 Du.AutoMapper.Collection 11.0.2-preview.local 和同批基础包、适配器。Extension 的转换器与 Ignore 扩展直接引用引擎，使用相同源码重编。直接引用 16 的调用方也须重编。缺省统一研究路线保留 16/13、Hangfire.Core 1.8.24 和 SqlSugarCore 5.1.4.216，只限本地研究与历史复验。

Mit14 使用 Hangfire.Core 1.8.25。Infrastructure 注册控制器需要宿主启用 AbpAspNetCoreModule 并提供 ASP.NET Core 服务。EF Core SQL Server 取 net10.0 适用的 10.0.16。

### Mit14 内部准备的三库批

本批用 SqlSugarCoreNoDrive 5.1.4.222 替换 SqlSugarCore，直接引入 Microsoft.Data.SqlClient 8.0.0、Npgsql 11.0.0、Microsoft.Data.Sqlite 11.0.1，保留 SQLitePCLRaw.bundle_e_sqlite3 3.0.5。SqlClient 的 Microsoft.Bcl.Cryptography 下限 10.0.15 命中 [GHSA-jhxf-6qff-p2jg](https://github.com/advisories/GHSA-jhxf-6qff-p2jg)，由 Abp.SqlSugar 直接约束到 11.0.1。单根验证须核还原图、公告及运行资产，不能靠宿主提升版本。

- 原 Mit14 批仍以原源码、SqlSugarCore 5.1.4.222 和原锁复验。新批不随附 MySQL、Oracle、达梦、Kdbndp 或 Oscar 驱动，也不引入 DuckDB。依赖已移出驱动的调用方不能直接沿用本批，其他驱动未作补装验证。
- NoDrive 传递依赖 SystemCommon 8.5.0。还原图中两包都提供同名 SqlSugar.dll，后者版本 5.1.4.169。核实 SDK 冲突解析后，编译引用、实际复制、deps、输出与实载只能选中 NoDrive 的 5.1.4.222。检查每个入口的 ResolveReferences、ReferencePath 和 ReferenceCopyLocalPaths，类库没有复制项时另查最终应用。包内与实载 DLL 的 SHA-256 应为 `8f6140bb488c01336e3265c63f38d8c87ba98c647c7f68360b1951a49ffa181a`。
- NoDrive 保留未选驱动的程序集引用元数据。对应用和模块执行注册扫描，禁止在本批镜像、依赖包、产物或实载中引入 Oscar。直接对 SqlSugar 程序集调用 GetTypes() 或遍历全部方法签名可能要求未选驱动，不在本批支持范围。

### 制包参数

独立制包指定 `DuUnifiedPack=true`，按版本精确取父包。源码和制包用相同的映射版本参数。

在仅含批准输入的独立副本中执行，保留仓库布局、构建属性、资源和许可文件。源码副本与制包副本分开，独占 HOME、NuGet 缓存和输出。各版本从已核准的同批清单取值。配置文件清除继承源和回退目录，受控包仅映射到本批离线源。开发时源内只需两件 Du 映射包及外部依赖。制包前把十件基础、适配器和映射两包放入专用源，`feed` 指向该平面源。确认四个新 ID 与版本组合均未占用，制包期间不得改写上游。

```bash
common=(-p:DuUnified=true -p:DuUnifiedMapperLine=Mit14 -p:DuUnifiedFrameworkVersion="$framework"
        -p:DuUnifiedEngineVersion="$engine" -p:DuUnifiedCollectionVersion="$collection"
        -p:DuUnifiedExtensionVersion="$extension" -p:GeneratePackageOnBuild=false
        -p:RestoreConfigFile="$config")

# 在源码副本中构建，两个入口覆盖四个扩展。
dotnet build src/Abp.Infrastructure/Abp.Infrastructure.csproj -c Release "${common[@]}"
dotnet build src/Abp.Web.Extension/Abp.Web.Extension.csproj -c Release "${common[@]}"

# 在独立制包副本中逐件执行并核验，前一项合格后才允许下游还原。
# name 依次取 Abp.Extension、Abp.Web.Extension、Abp.SqlSugar、Abp.Infrastructure。
# 与基础包采用相同的空 Source Link 结构，源码全部嵌入，不声明远程映射。
mkdir -p "$out"
printf '%s\n' '{"documents":{}}' > "$out/local-sources.json"
dotnet pack "src/$name/$name.csproj" -c Release "${common[@]}" -p:DuUnifiedPack=true \
  -p:SourceLink="$out/local-sources.json" --output "$out/$name"

# 本件通过下述核验后，才将它加入下游源。
test ! -e "$feed/Du.$name.$extension.nupkg" && cp -n "$out/$name/Du.$name.$extension.nupkg" "$feed/"
```

核对有效导入及 Compile、实际还原和依赖闭包、主包与符号包的 nuspec、程序集及严格 API。PDB 必须与输出配对，源码及生成文件全部嵌入并逐件核验。未提交的本地工作树以独立输入清单和嵌入源码定位，禁用外围仓库的 SourceLink。保留第三方声明及 Infrastructure 的 ModuleZeroTemplate.LICENSE。变更实物须换号，重新核查受影响的下游。

## 用实际包复验

分别复制以下各测试工程到无框架源码的独立目录。每个工程从空缓存用 `dotnet restore --configfile "$config"` 传入表中参数，再用同一参数运行 `dotnet test -c Release --no-restore --logger trx` 或 `dotnet build -c Release --no-restore` 后直接执行产物。

| test 下的工程 | 还原、构建与测试参数 | 必验行为 |
| --- | --- | --- |
| Unified.AutoMapper.Tests | `-p:DuUnifiedFrameworkVersion="$framework"` | 6 项。配置、Castle、静态入口、更新、按键集合、SQLite 投影、有限层级及加载上下文 |
| Unified.Worker.Tests | `-p:DuUnifiedExtensionVersion="$extension"` | 5 项。配置、宿主代理与默认注册、受保护成员、回调异常隔离和下一周期调度 |
| Unified.Hangfire.Tests | `-p:DuUnifiedExtensionVersion="$extension"` | 7 项。同步与异步队列、Cron 和触发、重复启动、计划与锁冲突、真实进程内作业和指标 |
| Zero.Settings.PackageConsumer | `-p:ExtensionVersion="$extension"` | SQLite 设置写入、更新与跨区域读回 |
| FrameworkExtensions.PackageConsumer | `-p:ExtensionVersion="$extension"` | 工作单元连接、事务、超时和回滚，本地化、异常响应和日期绑定 |

核实 TRX 中执行数与通过数，零匹配或跳过不能放行。另从四个独立目录各直接引用一个扩展包启动相应模块，回查每个已加载程序集的路径和摘要。旧写新读与新写旧读只在隔离进程间传递合成数据库和预期值。

### 单根模块与设置互读

[单根入口](../test/Unified.Extensions.Consumer/Program.cs) 用 `ExtensionRoot` 分别选择上表四个工程名。每次从空目录开始。实包模式只复制该测试工程，不导入框架源码属性。源码模式在统一源码副本的 test 目录保留工程相对路径，传入上方 common 参数。校验结果以程序退出码及最后一行的进程、版本、加载上下文、路径和摘要为准。按实际装载与可达闭包分别核对，未加载的程序集只核实提供方与输出。测试使用本机合成数据，不连接外部数据库。

```bash
# 在单根测试工程目录中，二选一
dotnet build -c Release -p:ExtensionRoot="$name" -p:ExtensionVersion="$extension" -p:RestoreConfigFile="$config"
# dotnet build -c Release -p:ExtensionRoot="$name" "${common[@]}"
dotnet bin/Release/net10.0/Unified.Extensions.Consumer.dll
```

- Extension 启动适配器和扩展模块，校验映射配置，执行布尔、整数、字符串及可空日期转换，再更新既有对象并保留忽略成员。
- SqlSugar 启动仓储模块，从容器解析工厂，通过仓储推断 SQL Server、PostgreSQL 和 SQLite 类型。验证非默认配置优先，前两种仅创建关闭的连接并生成参数化 SQL。SQLite 用内存库核实连接、事务、超时、写入、读回和回滚。真实服务和完整仓储行为须分别验收。
- Web.Extension 与 Infrastructure 各用独立 ASP.NET Core 服务容器，检查异常处理、控制器模块和程序集各注册一次。

设置入口保留无参内存库验证。用原图和新图分别构建后，下例在独立进程间传递两个此前不存在的合成库路径。两端的 DLL、依赖文件与运行目录保持独立，读端以只读方式打开。

```bash
dotnet "$oldSettings" write "$scratch/old.db"
dotnet "$newSettings" read  "$scratch/old.db"
dotnet "$newSettings" write "$scratch/new.db"
dotnet "$oldSettings" read  "$scratch/new.db"
```

## 后台工作者引文范围

2026-12-22 核对经典仓提交 7f0e896eeba4a387948d5332bab1417f81d34ddf 和 88f14c4f8。引入时 [同步后台工作者](../src/Abp.Extension/BackgroundWorker) 的 BackgroundWorker、IBackgroundWorkerDo、IBackgroundWorkerProxy、PeriodicWorkerPxoxy、WorkerConfig 五个文件及 [AbpExtensionModule](../src/Abp.Extension/AbpExtensionModule.cs) 注册点均标注 [94pm 原文](https://www.cnblogs.com/94pm/p/6803829.html)。本次回读为 HTTP 404。

这些文件随 Abp.Extension 编译。BackgroundWorker&lt;T&gt;.Start 把 DoWork 与配置交给 IBackgroundWorkerProxy，默认注册 PeriodicWorkerPxoxy，以 IntervalSeconds 驱动 AbpTimer。可选 HangfireWorkerProxy 也实现该接口并读取同一配置，但未标注该链接。异步代理另行注册。注册本身不能证明具体业务任务已经运行，也不能据接口复用认定其实现来自同一文章。

旧版保留对应注释、原有署名、[仓库许可](../LICENSE.md)及随附通知。2026-12-22 的检查确认了引文位置、引入提交和调用范围。

2026-12-23，独立实现完成并冻结候选实物后，主审回读原址仍为 HTTP 404。[Internet Archive 存档](https://web.archive.org/web/20171218192604/http://www.cnblogs.com/94pm/p/6803829.html)（2017-12-18 19:26:04 UTC）及其原始视图均返回 HTTP 200。文题为《Abp后台工作者类使用hangfire》，署名“产品经理是条狗”（94pm），页面标注 2017-05-04 14:32。原始视图页面 SHA-256 为 `fc74e921e8261ff43daa4a58adce47413aa4478cc6afbb1cf9bc7de26811d383`。

存档中的同步工作者及 Hangfire 示例与历史引文相关。页脚有版权声明，未见明确的代码再分发许可。这些材料不足以认定历史版本逐字复用了示例或已获授权。存档未用作独立实现的输入，此次补记未回改任何包。本次决定不批准新增分发或重新许可历史引文及对应旧实现，也不允许复制旧实现入新件或用旧件替换新件。若需复用旧表达，维护者须先补齐可存档的权利链和覆盖相应用途的许可。

### 同步工作者的独立实现与复验

10.6 稳定候选以已签 `Du.Abp.Extension 0.2.0-preview.2` 的公开及受保护 API、黑盒行为、模块注册上下文和框架 `AbpTimer` 契约为依据，独立编写上述五个类型并明确默认注册的单例生命周期。保留六处历史引文、原署名、许可及随包通知。既有引文和原文许可疑点仍归于历史版本。实施者未阅读旧实现及文章正文。主审在新实现冻结后比对了历史源码。定时器的受保护字段、构造、赋值和启动存在相同表达，名称和签名受旧调用方约束。事件处理与故障隔离另行实现。同步和异步 Hangfire 代理均未重写。

### 10.6 同步工作者的产品决定

2026-12-23，产品负责人结合独立开发记录、历史比对和旧调用方回归，接受下列六份源码的剩余风险，批准按仓库 MIT 许可及原通知公开提交、纳入正式候选输入和开展离线制备验证。范围以 `src/Abp.Extension/` 下的相对路径和文件原始字节摘要共同限定。

| 文件 | SHA-256 |
| --- | --- |
| `AbpExtensionModule.cs` | `492d7775c9e2f1a784ed3d7542acabecdbead27c03b4cef537985deb7150b8ca` |
| `BackgroundWorker/BackgroundWorker.cs` | `cda9c3ef37050630d8e14fee5090e38965fa40e66c24d869ab3b430656249227` |
| `BackgroundWorker/IBackgroundWorkerDo.cs` | `e6aac9ee5901838ded1b7d761b59b6ece8bbb237f628b067b92eda4742afd3a2` |
| `BackgroundWorker/IBackgroundWorkerProxy.cs` | `6383b8d5475378b832cec90b5b8f71b132380efca58ba77fbb236b3e4db6c894` |
| `BackgroundWorker/PeriodicWorkerPxoxy.cs` | `66a4ad975713c861b78993065418930102aef6c636f3daf195bfce0f98b7143f` |
| `BackgroundWorker/WorkerConfig.cs` | `4c3a7438dfe93646bfd1a91de70e70df53bdf5fee538793732461604ce6f4e6e` |

此决定不代表原作者授权或法律意见，不放行正式发行。代码相似行数和测试结果均不能证明权属。保留历史引文、Volosoft 与扩展署名、第三方通知及许可正文。签发前，维护者须复核 Git 来源、独立留存的摘要、完整通知及随包用语。发现新来源争议、实质相似证据、旧实现回流或任何输入及通知变化时，立即停止沿用本决定并重新审查。

### 同步工作者的兼容行为与复验

- 原有调用方可继续派生 `BackgroundWorker<T>`，保留 `PeriodicWorkerPxoxy` 拼写。启动只转交当前工作方法、泛型类型和配置，不改变工作者的 `IsRunning`。宿主在模块初始化前注册的同步代理优先。
- 周期代理按 `IntervalSeconds` 设置毫秒周期。立即执行取决于传入的 `AbpTimer.RunOnStart`，默认关闭。受保护的 `DoWork()` 直接调用时保留原异常，定时事件边界记录失败并让后续订阅者及下一周期继续运行。Hangfire 使用自身的 `TriggerOnStartup`、Cron 和队列，默认队列为 `default`。
- 源码回归在上文独立源码副本中运行 `dotnet test test/Unified.Worker.Tests -c Release "${common[@]}" --logger trx`。按上表从空缓存分别测试签后对照包和待验实包，保留两组独立输出及 TRX。用严格 ApiCompat 核参数名和可见成员，比较真实加载的程序集摘要。再复制候选测试输出到新目录，只将测试程序集换成按旧包编译且摘要不变的版本，分别执行 `dotnet vstest Unified.Worker.Tests.dll --logger:trx` 与 `dotnet vstest Unified.Hangfire.Tests.dll --logger:trx`。旧图、新图重编和不重编换图均须通过。
