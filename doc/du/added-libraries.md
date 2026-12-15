# 新增库与功能

[文档导航](../README.md) · [选包指南](package-guide.md) · [原库变更](framework-changes.md)

相较于经典源码基线，`src/` 下新增了以下七个可选库。表中包名用于选择依赖，实际可用版本见[选包指南](package-guide.md)。

| NuGet ID | 程序集 | 注册或调用入口 | 默认解决方案 |
| --- | --- | --- | --- |
| [Du.Abp.Extension](#通用扩展) | `Abp.Extension.dll` | `AbpExtensionModule` | 包含 |
| [Du.Abp.Web.Extension](#web-扩展) | `Abp.Web.Extension.dll` | `AbpWebExtensionModule` | 单独构建 |
| [Du.Abp.SqlSugar](#sqlsugar-仓储) | `Abp.SqlSugar.dll` | `AbpSqlSugarModule` | 单独构建 |
| [Du.Abp.Infrastructure](#基础设施模块) | `Abp.Infrastructure.dll` | `AbpInfrastructureModule` | 单独构建 |
| [Du.Abp.Serilog](#日志与遥测) | `Abp.Serilog.dll` | `SerilogConfigurer.Configure` | 单独构建 |
| [Du.Abp.OpenTelemetry](#日志与遥测) | `Abp.OpenTelemetry.dll` | `AddOpenTelemetrySetup` | 单独构建 |
| [Du.DapperExtensions](#独立-dapper-映射) | `DapperExtensions.dll` | `DapperExtensions.DapperExtensions` | 包含 |

## 通用扩展

[AbpExtensionModule](../../src/Abp.Extension/AbpExtensionModule.cs) 依赖经典 AutoMapper 模块。仅使用[分页类型](../../src/Abp.Extension/Data/Pagination/)或[下拉选项](../../src/Abp.Extension/Data/SelectList/)时，引用程序集即可。需要设置拦截器、后台工作者注册或通用映射时，在应用模块声明依赖。

```csharp
using Abp;
using Abp.Configuration;
using Abp.Modules;

[DependsOn(typeof(AbpExtensionModule))]
public class OrdersModule : AbpModule
{
}

public class OrderSettings : ISettings
{
    [AutoSettingDefinition(20, SettingScopes.Tenant, isVisibleToClients: false)]
    public virtual int PageSize { get; set; }
}
```

将设置类放在 ABP 扫描的程序集内，并通过容器解析。直接 `new OrderSettings()` 会绕过代理。上例的默认值来自设置定义，普通 C# 属性没有赋初值。[设置键](../../src/Abp.Extension/Configuration/AutoSettingsUtils.cs)为 `OrderSettings.PageSize`，重命名类或属性前先处理已有设置。

- **设置作用域**　[拦截器](../../src/Abp.Extension/Configuration/AutoSettingsInterceptor.cs)根据声明的作用域和当前会话选择写入对象。租户设置使用 `AbpSession.TenantId`。仅切换工作单元租户不会切换会话。没有会话租户时，租户级设置会回退到应用级写入。后台任务要特别核对这一点。参见 [ISettings](../../src/Abp.Extension/Configuration/ISettings.cs) 和[设置读写测试](../../test/Zero.Settings.PackageConsumer/Program.cs)。
- **公共类型**　[数据类型目录](../../src/Abp.Extension/Data/)还提供图表、树、上传项和通知数据。需要分页参数时可从 `GridParam`、`DataTablesParam` 及对应结果类型开始。[通用辅助方法](../../src/Abp.Extension/Helpers/)包括时间、图像与验证码相关接口和实现。
- **审计归档**　模块注册 [NullAuditLogArchiveRepository](../../src/Abp.Extension/Application/AuditLog/NullAuditLogArchiveRepository.cs) 作为空实现。需要查询历史审计记录时，确认宿主实际解析到可读取归档的实现。
- **对象映射**　模块会注册布尔值与整数、字符串之间的转换，以及日期、可空日期与字符串之间的转换。已有自定义转换器时需检查重复注册和区域格式。
- **后台任务**　[同步工作者](../../src/Abp.Extension/BackgroundWorker/)与[异步工作者](../../src/Abp.Extension/BackgroundWorkerAsync/)有各自的代理。[Hangfire 扩展](../../src/Abp.Extension/HangFire/)提供服务池、任务锁和运行指标。用[工作者测试](../../test/Unified.Hangfire.Tests/HangfireTests.cs)核对重复启动、周期计划和手动触发。另见[两种 HangFire 集成](framework-changes.md#hangfire-与测试支持)。

## Web 扩展

[AbpWebExtensionModule](../../src/Abp.Web.Extension/AbpWebExtensionModule.cs) 依赖 ASP.NET Core 模块，按约定注册程序集。宿主仍需在 MVC 配置中选择路由约定、模型绑定器和过滤器。下面以已有的 `IMvcBuilder mvc` 为例，优先使用日期绑定器。

```csharp
using Abp.WebApi.Controllers.Binders;
using Microsoft.Extensions.DependencyInjection;

mvc.AddMvcOptions(options =>
    options.ModelBinderProviders.Insert(0, new MyDateTimeModelBinderProvider()));
```

[日期绑定器](../../src/Abp.Web.Extension/WebApi/Controllers/Binders/MyDateTimeModelBinderProvider.cs)把数字解释为 Unix **毫秒**并转至宿主本地时区。普通文本按输入的区域设置解析。空白、`"null"` 和 `"undefined"` 对可空日期产生空值，对必填日期产生模型错误。替换前先确认客户端使用秒还是毫秒。

[控制器基类](../../src/Abp.Web.Extension/WebApi/Controllers/AbpApiController.cs)与[命名空间路由](../../src/Abp.Web.Extension/Web/MVC/NamespaceRoutingConvention.cs)可按需采用。路由模板里的 `/[namespace]` 会按控制器命名空间中 `.Controllers` 之后的部分展开。[HandleJsonExceptionAttribute](../../src/Abp.Web.Extension/Web/MVC/HandleJsonExceptionAttribute.cs)将异常标为已处理，并以 HTTP 500 返回异常消息的 JSON 字符串。对外接口启用前先核对消息内容与客户端约定。

## SqlSugar 仓储

[AbpSqlSugarModule](../../src/Abp.SqlSugar/AbpSqlSugarModule.cs) 位于 `Abp.SqlSugar` 命名空间。需要在同一工作单元内使用 SqlSugar 时，先确定由谁提供实体信息、连接和事务。

1. 在应用模块中声明 `[DependsOn(typeof(AbpSqlSugarModule))]`。应用可实现并注册 [ISqlSugarDbContextProvider](../../src/Abp.SqlSugar/Configuration/ISqlSugarDbContextProvider.cs)，提供上下文类型和实体信息。
2. 只要存在这类提供者，模块就用它们注册仓储。没有提供者时才从 `ISecondaryOrmRegistrar` 路径获取信息。已有 EF 集成可检查[反射回退实现](../../src/Abp.SqlSugar/Configuration/EfReflectionEntityTypeInfoProvider.cs)。
3. 用 `Configuration.Modules.AbpSqlSugar()` 查看[配置](../../src/Abp.SqlSugar/Configuration/AbpSqlSugarConfiguration.cs)。多租户过滤、软删除过滤以及创建、修改、删除审计默认开启。按实际查询路径检查过滤结果，原生 SQL 需单独验证。

[实包消费者](../../test/FrameworkExtensions.PackageConsumer/Program.cs)用 SQLite 核对客户端与调用方使用同一连接、同一事务和指定超时，并验证回滚。接入其他数据库时，在该 Provider 上重复这些检查。

## 基础设施模块

[AbpInfrastructureModule](../../src/Abp.Infrastructure/AbpInfrastructureModule.cs) 同时依赖 EF Core 与 SqlSugar，包含[设置、作业和升级服务](../../src/Abp.Infrastructure/Infrastructure/)。只使用其中的通用 DTO 时，可先检查 `Abp.Extension` 是否足够。

| 需求 | 对应实现 |
| --- | --- |
| 应用设置、用户偏好读写 | [SettingService](../../src/Abp.Infrastructure/Infrastructure/Settings/SettingService.cs) · [UserPreferenceAppService](../../src/Abp.Infrastructure/Infrastructure/Settings/UserPreferenceAppService.cs) |
| 写入作业日志、按任务名检查当日执行情况 | [BackgroundJobService](../../src/Abp.Infrastructure/Infrastructure/BackgroundJob/BackgroundJobService.cs) |
| 查询版本列表、检查可用更新 | [VersionAppService](../../src/Abp.Infrastructure/Infrastructure/Upgrade/VersionAppService.cs) |

启用前逐项核对宿主行为。

- 默认注册 `AbpInfrastructureDbContext`，优先沿用现有连接，否则使用连接字符串。[配置器](../../src/Abp.Infrastructure/AbpInfrastructureDbContextConfigurer.cs)使用 SQL Server。
- `SkipDbContextRegistration` 仅跳过上下文注册。模块的 `PreInitialize` 仍将 `Configuration.EntityHistory.IsEnabled` 设为 `false`，并添加设置、权限和本地化提供者。依赖实体历史的应用应检查初始化后的实际值。
- `Initialize` 会以 `infrastructure` 为模块名生成应用服务控制器。检查宿主的 MVC 服务、生成路由与权限配置。

## 日志与遥测

两个工程可以独立使用。宿主组合启用时共用一份配置，并为每种信号保留一个导出入口。

| 需要的信号 | 宿主接入 | 验证 |
| --- | --- | --- |
| 结构化日志 | [Abp.Serilog](../../src/Abp.Serilog/Logging.cs) 提供 `AbpSerilogModule`、`SerilogConfigurer.Configure` 和请求中间件 `AbpSerilogMiddleware` | 经 Castle 写入一条标记，核对本地文件只出现一次，退出后释放日志对象 |
| 追踪和指标 | [Abp.OpenTelemetry](../../src/Abp.OpenTelemetry/Setup.cs) 提供 `services.AddOpenTelemetrySetup(configuration, assemblyPrefix)` | 核对业务 Activity、指标和服务身份。使用切面的项目还要按[组件测试](../../test/Observability.Tests/Program.cs)配置织入 |
| 三种信号 | 统一服务名、版本、实例及 OTLP 配置 | 通过[接收端](../../test/Observability.Receiver/)核对日志、追踪和指标，避免重复注册 Provider |

远程导出默认关闭。`OpenTelemetry:IsEnabled` 为 `false` 时，`AddOpenTelemetrySetup` 直接返回。启用时按[OTLP 接线](../../nupkg/observability.md#otlp-接线)提供身份、端点、协议和认证头，检查是否已有其他导出配置。HTTP/Protobuf 使用基址，gRPC 入口限定回环根地址。认证信息由宿主注入。

## 独立 Dapper 映射

[Du.DapperExtensions](../../src/DapperExtensions/) 提供独立的表和列映射、动态表名、谓词及 SQL 方言。它与经典 `Abp.Dapper_Extensions` 存在同名类型。

- 只使用经典仓储或原静态映射入口，直接引用 `Du.Abp.Dapper` 即可。独立引擎作为运行时依赖随包引入。
- 只使用独立映射，直接引用 `Du.DapperExtensions`。
- 同时调用两套 API，直接引用同批两个包，用别名区分静态类。过滤器签名仍使用经典谓词类型。

```csharp
using ClassicMapping = Abp.Dapper_Extensions.DapperExtensions;
using StandaloneMapping = DapperExtensions.DapperExtensions;
```

参见[仓储兼容范围](../../src/Abp.Dapper/README.md)和[实包调用示例](../../test/Dapper.Package/Program.cs)。
