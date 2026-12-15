# 可选的日志与遥测工程

10.6 统一构建的两件观测包采用[集成与观测制包入口](README.integrations.md)。宿主接入见[日志与遥测](../doc/du/added-libraries.md#日志与遥测)、[本地 Serilog](#本地-serilog) 和 [OTLP 接线](#otlp-接线)。

## 10.5 组件验证

在经典仓根目录使用 global.json 所列 SDK 和 Python 3，最后一个参数为全新目录。默认只用 nuget.org，也可以指定单一公开包镜像 `--source 绝对路径`。每次调用独占缓存、还原图和输出，核对框架身份后运行测试。

```sh
python3 -B nupkg/build-observability.py Source Serilog "$run/source-log"
python3 -B nupkg/build-observability.py Original OpenTelemetry "$run/original-otel"
python3 -B nupkg/build-observability.py Du Both "$run/du-both"
```

三个组合均可选择 Source（默认上游 10.5.1）、Original（上游 10.5.0）或 Du（10.5.4，Web.Common 10.5.1）。直接构建单工程可用 `dotnet build src/Abp.Serilog -p:ObservabilityLine=Source --artifacts-path "$run/log"`，遥测项目路径为 src/Abp.OpenTelemetry。调用方使用切面时需直接引用 AspectInjector 2.9.0，参见 [测试](../test/Observability.Tests/Program.cs)。两个项目均未加入默认解决方案，默认关闭制包。

### 来源和边界

- Abp.Serilog 根据旧版 1.0.0.0 公开类型、属性默认值和调用结果独立实现。SQL 和 EF 异常仅保留类型、号码或操作，没有迁入旧展开器。测试检查经典模块发现和关闭远程导出时的本地管线。
- Abp.OpenTelemetry 根据同版公开方法、织入特性和观测结果独立实现。Names.cs 由公开常量和枚举重建。只保留兼容名称，不授权采集对应信息。测试以真实监听器核对两个切面各触发一次。
- 未复制旧项目、私有构建文件或上游示例。已在隔离测试宿主验证远程导出和探针，协调仓另在 macOS ARM64 验证了模板三种编排组合、独立回退和产品兼容副本。此处的测试命令仅覆盖组件。两工程是新版修复的唯一来源，原库仅保留旧线。未交付或获准外发，织入产物含本机符号路径。依赖含预发布的 Hangfire instrumentation，仅允许下述本地试验。

### 显式本机制包与独立消费

只在经过审查的普通导出目录从根运行。候选使用经典仓基线 `17724930b205d27ae6ef86a69da29a01635f2ceb` 的 global.json、Directory.Build.props，按候选清单逐件叠加两个项目、测试及本节入口。不得从其他工作树、私有旧实现或未审目录取件。入口会收集两项目顶层所有 .cs，先核对文件白名单和摘要。批次与基线在 pack-observability.py 中固定，原始基线不包含候选。变更输入须另选空闲批号，不得用重制包替换已锁定的归档。

`mirror` 指只含已核对公共依赖的本机绝对路径，Du 还需 Du.Abp、Du.Abp.AspNetCore 10.5.4 和 Du.Abp.Web.Common 10.5.1。镜像禁止放入待验两包。关闭外部源和额外 MSBuild 导入，使用全新的 run 路径。以下示例按独立镜像执行，指定 `line=Original` 可验证另一条线。

```sh
line=Du
python3 -B nupkg/pack-observability.py "$line" "$run/$line" --source "$mirror"
for mode in Both Serilog OpenTelemetry; do
  python3 -B nupkg/verify-observability.py "$run/$line" "$mode" "$run/tests/$line/$mode" --source "$mirror" || exit 1
done
```

- 仅制包命令显式导入 Observability.targets。Du 批次为 `0.2.0-preview.obs1`，Original 为 `0.2.0-preview.obs1orig`，分别精确依赖各自框架。Original 将旧下限收紧到 10.5.0。升级框架前需重验。未接入任何发布任务。
- `feed` 保存 nupkg 和 snupkg，`manifest.json` 登记包、符号、DLL、PDB 的 SHA256 和依赖。包内 inputs.json 给出实际文件摘要。跨目录消费先由可信回执核对 manifest 和文件，只传递所选线两份 nupkg。独立测试从空缓存按精确版本运行，核对 assets、deps、包来源及 loaded.json。消费端若用特性须直接引用 AspectInjector 2.9.0。
- TERMS.txt 限内部验证。未经来源、依赖许可与通知、预发布依赖、符号路径和可取提交复核，不得公开。当前 OpenTelemetry.Instrumentation.Hangfire 1.17.0-beta.1 引入 Hangfire.Core，独立还原为 1.7.0，需复核对应授权选项和通知。织入后 DLL 的 CodeView 仍记录本机 PDB 路径，不可外发。符号包不作为公共 Source Link 凭证。

## 本地 Serilog

在宿主模块声明 `[DependsOn(typeof(AbpSerilogModule))]`，在 AddAbp 回调内只调用一次 `SerilogConfigurer.Configure(options.IocManager.IocContainer, configuration)`。切回 Log4Net 时只注册原设施。沿用 UseAbp 的 Castle 桥接，避免额外配置宿主控制台或其他未过滤的日志提供程序。返回值可以忽略，设施持有 logger。正常退出与后续启动失败都要释放容器或 logger，仅释放 AbpBootstrapper 不足以关闭文件。刷新最多等待两秒，超时在标准错误报告，后台继续释放，进程提前退出可能丢失尾部事件。

在路由、租户解析及各认证步骤之后、授权之前使用一次 `app.UseMiddleware<AbpSerilogMiddleware>()`。身份在入口读取，旧调用早于认证时按匿名处理。未处理异常按 5xx 记录，最终由外层重写的状态可能不同。中间件作用域内跳过 /health、/healthz、/alive、/static 和无端点的带扩展名请求。其他探针和静态资源应在宿主提前分流。

```json
{
  "OpenTelemetry": { "IsEnabled": false },
  "Serilog": {
    "MinimumLevel": { "Default": "Information", "Override": { "Microsoft": "Warning" } },
    "EventNames": [ "CheckoutAccepted" ],
    "WriteTo": {
      "local": { "Name": "File", "Args": { "path": "logs/app-.log", "rollingInterval": "Day" } },
      "terminal": { "Name": "Console" }
    }
  }
}
```

- WriteTo 可用数组或字典。File 支持 shared、rollOnFileSizeLimit、fileSizeLimitBytes 和 retainedFileCountLimit。按规范化的绝对路径忽略大小写去重，宿主避免符号链接别名或重叠滚动路径。Console 也可用 `Serilog:Console:IsEnabled`。同一目标重复声明启动失败。关闭导出时跳过旧 Seq 配置，未验证生产 Seq。未配置目标时不写出。
- 文件与控制台固定为紧凑 JSON。旧 outputTemplate、自定义增强器、原始消息、输入作用域、SQL、异常消息及堆栈均不透传。按 EventName 查询 HttpRequestCompleted、ApplicationError 或 ApplicationLog。EventNames 只放经过审查的静态事件名，按完整消息模板匹配，不配置动态值或敏感内容。可用 Route、Method、StatusClass、ExceptionType、Operation、SqlNumber 排查，活动存在时可用 `@tr`、`@sp` 关联。
- 默认无身份字段。仅在隔离本机、全部数据为合成样例时可显式设 `Serilog:SyntheticIdentity=true`，根据认证和 IAbpSession 写租户、用户及模拟者数字 ID。不要在真实数据环境启用。现有选项可重命名这四项，其余名称保留 API，未采集。
- [日志回归](../test/Observability.Tests/LoggingTests.cs) 在 Serilog 和 Both 组合自动运行。使用独立临时文件、并发合成请求、构造的 SQL/EF 异常和内存接收器。慢接收器用例预期出现一次“Serilog 刷新超时。”，随后验证释放完成。

## OTLP 接线

两个工程各自编译 [OtlpSettings.cs](../src/Abp.Serilog/OtlpSettings.cs)，源码构建保留相对位置。独立安装日志程序集时只调用上述 Configure。仅需追踪和指标时在宿主的 ConfigureServices 内调用一次 `services.AddOpenTelemetrySetup(configuration, ["MyApp"])`，保留日志设施。合装时两入口使用同一份已固定、启动期间不重载的 IConfigurationRoot，不再调用 ServiceDefaults 的 OpenTelemetry 注册。以 ASP.NET Core 标准宿主启动和停止，让宿主执行 IStartupFilter、托管服务并释放容器。

- 默认关闭。显式设 `OpenTelemetry:IsEnabled=true`，填写 `OpenTelemetry:Service:Name`、`Version` 和 `Instance` 三项稳定标识。分别对应 service.name、service.version 和 service.instance.id。用 `OpenTelemetry:Otlp:Endpoint` 设置 HTTP(S) 基址，可保留代理子目录，禁止查询串、凭据和信号后缀。生产端使用受信的 HTTPS 地址。协议 `OpenTelemetry:Otlp:Protocol` 默认 http/protobuf，自动添加各自的 /v1/logs、/v1/traces、/v1/metrics。grpc 仅接受回环根地址，使用各服务的 Export 方法。
- 通过进程内配置或密钥提供程序传入 `OpenTelemetry:Otlp:Headers`。必填，格式为以逗号分隔的 name=value，值保留空格与后续等号，不支持逗号转义。启动检查排除空值、换行、重名及传输控制头。不要将凭据写入配置样例、命令行或诊断。关闭时跳过 Seq，启用后如同时声明 Seq 或其他 OpenTelemetry 目标会拒绝配置。旧生产组合需先决定唯一远端目标，不会自动切换。
- 编排宿主在构造配置前验证本轮动态回环端点和认证来源，拒绝独立配置及信号覆盖。映射后移除进程和配置中的 OTEL_EXPORTER_OTLP*、OTEL_RESOURCE_ATTRIBUTES，OTEL_SERVICE_NAME 如存在必须一致。未显式开启时不根据环境自动启用。两模块不验证编排资源归属，也不读取 Aspire API。
- 同步及异步传输都使用专用处理器，不跟随重定向，不用系统代理，单次超时 1.5 秒。标准错误对每个信号每 30 秒最多报告一次传输失败、超时、HTTP 错误或 gRPC 状态异常。故障时仍写本地文件，检查接收结果才能判断送达。缓冲区满、进程中止或接收端不可用可能丢事件。无持久补发保证。

## 信号和过滤

`OpenTelemetry:Tracing:Source`、`Metrics:Source` 是额外的 ActivitySource 与 Meter 名称数组，只注册经过审查的固定名称和元数据，不使用通配符。程序集前缀匹配已加载的程序集。追踪保留请求路由模板、方法、状态类别、异常类型和数据库操作类别。自定义跨度统一显示为 Application，切面仍按原 API 触发。SQL 命令、作业参数、异常详情与原始 URL 不导出。含事件或链接的跨度整体排除，可能导致父链缺段。Hangfire 库名包含 Hangfire 的 SQL 命令不记录。作业追踪需要宿主真实启动 Worker。

`abp.http.requests` 和 `abp.http.duration`（秒）只按 http.route、http.request.method 和 status.class 分组。静态无路由文件、/static、/view-resources、/hangfire、/health、/healthz、/alive 排除业务统计。基础 HTTP、Kestrel、运行时 Meter 仍反映总负载，包括健康轮询和出站导出。探针默认关闭，需同时开启总开关和 `OpenTelemetry:Probe:Enabled`，MetricName 默认为 abp.probe.count，IntervalSeconds 默认 30。指标每五秒导出，流量对照时关闭探针。自定义 Meter 过滤全部标签，禁用 exemplar。切面保留固定函数、模块、结果与静态 SLO 维度。Task 和 ValueTask 完成后才记账，取消计入错误，ValueTask 通过共享 Task 观察完成。

## 回环复验

仅在隔离环境运行。使用本轮新建的 SQL Server 2022 容器，端口仅绑定本机，随机临时凭据通过 OBS_PORT 和 OBS_PASSWORD 环境变量注入。只对该实例 tempdb 执行参数化 SELECT，禁止接入既有数据库。Hangfire.InMemory 和 Hangfire.Core 仅用于该测试的真实入队与处理。测试自动监听动态回环端口，使用合成标记并将已检查的样本写到新的专用目录。测试完回收该容器和临时凭据。

```sh
dotnet build test/Observability.Receiver
for protocol in http grpc; do
  for mode in ok off probe wrong reject offline stall denied logging telemetry; do
    output="$run/$protocol/$mode"
    mkdir -p "$output"
    dotnet test/Observability.Receiver/bin/Debug/net10.0/Observability.Receiver.dll "$protocol" "$mode" "$output" || exit 1
  done
done
python3 -B test/Observability.Receiver/verify.py "$run"
```

denied 仅对 gRPC 生效。日志单接和遥测单接在同一测试工程内选择注册，独立安装由前述三线矩阵另验。测试不覆盖真实认证、生产队列、产品数据库、外部 TLS 和 Dashboard。
