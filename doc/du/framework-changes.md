# 原库变更与升级检查

[文档导航](../README.md) · [新增库](added-libraries.md) · [选包指南](package-guide.md)

本页按应用能观察到的变化整理。对照的是[经典 10.5.1 源码](https://github.com/dusdong/aspnetboilerplate/commit/6c4580c5e7ea41154696c071a53fd200059a768b)和当前分支。判断某个已发布版本是否包含相应修复时，另查[发行记录](https://github.com/dusdong/du.aspnetboilerplate/releases)。

| 现有代码或升级现象 | 先看哪里 |
| --- | --- |
| `using Abp.Dapper`、自定义仓储或同名映射类型 | [Dapper 仓储](#dapper-仓储) |
| `EF.CompileQuery`、切换租户、批量修改 | [EF Core 查询与批量更新](#ef-core-查询与批量更新) |
| 显式构造 `MapperConfiguration` 或映射集合 | [AutoMapper 适配器](#automapper-适配器) |
| 旧 AngularJS 页面加载 Razor 视图返回 404 | [应用视图](#应用视图) |
| 回调依赖代理、内网地址或重定向 | [Webhook 投递](#webhook-投递) |
| 项目可以编译，宿主却出现同名类型或程序集冲突 | [HangFire 与测试支持](#hangfire-与测试支持) · [选包检查](package-guide.md#替换依赖时检查什么) |

## Dapper 仓储

本仓在原 [Abp.Dapper 项目](../../src/Abp.Dapper/)中统一维护仓储实现。经典接口、EF 集成和原映射入口继续使用原全名。NuGet ID 为 `Du.Abp.Dapper`，程序集仍为 `Abp.Dapper.dll`。

| 使用方式 | 需要核对的行为 |
| --- | --- |
| 直接使用经典仓储 | 移除原 `Abp.Dapper` 包或重复 DLL，保留 `AbpDapperModule`。模块通过已有 ORM 注册器注册仓储。继续由宿主提供连接和事务。 |
| 调用内置仓储的新增方法 | 可用 `GetList`、`QueryData`、带超时或取消令牌的执行方法，以及分页和存储过程调用。用真实 Provider 检查参数、结果类型与回滚。 |
| 同时使用独立表映射 | 按[独立映射说明](added-libraries.md#独立-dapper-映射)显式引用同批 `Du.DapperExtensions`。检查同步与异步走同一方言、表名和属性映射。 |
| 自己实现仓储或过滤器 | 经典接口的默认实现不能替自定义仓储完成全部扩展操作。检查 [IDapperRepository](../../src/Abp.Dapper/Dapper/Repositories/IDapperRepositoryOfTEntityAndTPrimaryKey.cs) 中的默认方法及谓词类型。 |

[AbpDapperModule](../../src/Abp.Dapper/Dapper/AbpDapperModule.cs) 将工作单元的 `IsTransactionScopeAvailable` 设为 `false`。验证时让 EF 和仓储在同一个工作单元内写入，再回滚并从新连接读取。显式写标识列仅支持 SQL Server，还要验证冲突后同一连接可继续使用自动编号。

**自定义实现的兼容范围**　对照替换前的[经典仓储提交](https://github.com/dusdong/aspnetboilerplate/tree/527c2453f740bda76df9d253248af20c92315b44/src/Abp.Dapper)验证原调用。若自定义过滤器返回独立引擎的谓词类型，须改用经典 `Abp.Dapper_Extensions.Predicate` 中的对应类型。仅有返回类型不同的 C# 方法无法同时作为重载提供。见[签名与基类迁移说明](../../src/Abp.Dapper/README.md#兼容范围)。

验证入口包括[原仓储测试](../../test/Abp.Dapper.Tests/)、[EF Core 集成](../../test/Abp.EntityFrameworkCore.Dapper.Tests/)、[实包回归](../../test/Dapper.Package.Tests/)和[SQL Server 消费程序](../../test/Dapper.Package/Program.cs)。

## EF Core 查询与批量更新

先确认应用是否显式启用了 `UseAbpQueryCompiler`。EF Core 自动缓存普通 LINQ 查询，与应用直接调用 `EF.CompileQuery` 是两条不同的路径。

| 查询路径 | 应用应当看到的结果 |
| --- | --- |
| 默认配置，或明确关闭 ABP 查询编译器 | 使用模型查询过滤器。经典测试用同一个编译委托分别查询两个租户和宿主，按执行时的上下文返回数据。 |
| 启用 ABP 查询编译器，使用普通 LINQ | [查询提供者](../../src/Abp.EntityFrameworkCore/EntityFrameworkCore/AbpEntityQueryProvider.cs)和[数据库包装器](../../src/Abp.EntityFrameworkCore/EntityFrameworkCore/AbpEfCoreDatabase.cs)为本次查询建立编译上下文，结束或异常时恢复外层状态。 |
| 启用 ABP 查询编译器，显式编译的查询依赖 ABP 过滤器 | 缺少匹配的编译上下文时抛出 `AbpException`。优先改回普通 LINQ。没有配置过滤器的查询另有可运行用例。 |

使用 [AbpDbContextOptionsExtension](../../src/Abp.EntityFrameworkCore/EntityFrameworkCore/AbpDbContextOptionsExtension.cs) 时，`ReplaceService` 替换 `IDatabase` 或 `ICompiledQueryCacheKeyGenerator` 会在验证选项时引发异常。检查宿主或 Provider 是否注册了这类替换。

迁移自定义过滤器时，对照[编译范围实现](../../src/Abp.EntityFrameworkCore/EntityFrameworkCore/AbpEfCoreCurrentDbContext.cs)和[扩展示例](../WebSite/Articles/How-To/add-custom-data-filter-ef-core.md)。至少覆盖宿主、两个租户、软删除开关、嵌套查询和异步查询。回归可从[编译查询](../../test/Abp.EntityFrameworkCore.Tests/Tests/CompiledQueryFilter_Tests.cs)、[缓存复用](../../test/Abp.EntityFrameworkCore.Tests/Tests/CompiledQueryCache_Tests.cs)和[上下文恢复](../../test/Abp.EntityFrameworkCore.Tests/Tests/QueryCompilationScope_Tests.cs)入手。

**批量更新**　[BatchUpdateAsync](../../src/Abp.EntityFrameworkCore/EntityFrameworkCore/Repositories/EfCoreRepositoryExtensions.cs) 的更新参数由 `Expression<Func<SetPropertyCalls<TEntity>, SetPropertyCalls<TEntity>>>` 改为 `Action<UpdateSettersBuilder<TEntity>>`。若已有方法保存并传递旧表达式，需调整参数类型。直接传 lambda 的调用可参考[仓储回归](../../test/Abp.EntityFrameworkCore.Tests/Tests/Repository_Filtering_Tests.cs)。

```csharp
var affectedRows = await _postRepository.BatchUpdateAsync(
    setters => setters.SetProperty(post => post.Body, updatedBody),
    post => post.Title != "test-post-2-title");
```

同时检查受影响行数、其他租户的记录和已软删除的记录。

## AutoMapper 适配器

[Abp.AutoMapper](../../src/Abp.AutoMapper/Abp.AutoMapper.csproj) 是唯一的 ABP 映射适配器。它把引擎注册到 Castle，向应用提供 `IObjectMapper` 和 `MapTo`。制包使用 `Du.Abp.AutoMapper`，保留 `Abp.AutoMapper.dll` 和 `Abp.AutoMapper` 命名空间。`Du.AutoMapper` 提供映射引擎，`Du.AutoMapper.Collection` 负责按键匹配集合元素。

| 构建或消费方式 | 适配器及引擎 |
| --- | --- |
| 默认源码构建 | 引用 AutoMapper 14.0.0 和 AutoMapper.Collection 11.0.0，只构建程序集 |
| 公开的 10.6.0-preview.1 | `Du.Abp.AutoMapper` 配套 `Du.AutoMapper` 14.0.1 和 `Du.AutoMapper.Collection` 11.0.1 |
| 10.6 本地统一构建 | 同一适配器工程使用 16.2 / 13 系列的 Du 引擎和集合包，按[构建清单](../../nupkg/README.adapter.md)传入精确版本 |

迁移引用旧适配器的项目时，将工程引用改为 `src/Abp.AutoMapper/Abp.AutoMapper.csproj`。用包时改为与 `Du.Abp` 同批的 `Du.Abp.AutoMapper`，同步升级依赖旧适配器的扩展。原有 `AbpAutoMapperModule` 依赖、`IObjectMapper` 与 `MapTo` 调用可以保留。

[AbpAutoMapperModule](../../src/Abp.AutoMapper/AutoMapper/AbpAutoMapperModule.cs) 在统一构建时向 `MapperConfiguration` 传入 `NullLoggerFactory.Instance`。应用直接调用单参数构造函数时，升级到 16 系列需同时传入日志工厂。用[映射回归](../../test/Unified.AutoMapper.Tests/)检查容器解析、已有对象的原位更新、按键增删集合、关系数据库上的查询投影和递归深度。

## 应用视图

[AbpAppViewController.Load](../../src/Abp.AspNetCore/AspNetCore/Mvc/Controllers/AbpAppViewController.cs) 面向旧 AngularJS 页面按路径加载本地 Razor 视图。默认关闭，未启用或路径被拒绝时返回 404。普通 MVC 控制器直接调用 `View()` 不经过这个入口。

仅在仍有该需求的宿主中配置 [AbpAppViewOptions](../../src/Abp.AspNetCore/AspNetCore/Configuration/AbpAppViewOptions.cs)。以下代码将可加载目录限定为订单视图。

```csharp
using Abp.AspNetCore.Configuration;
using Microsoft.Extensions.DependencyInjection;

public static class ViewConfig
{
    public static void EnableOrderViews(IServiceCollection services)
    {
        services.Configure<AbpAppViewOptions>(options =>
        {
            options.IsAppViewLoadingEnabled = true;
            options.AppViewAllowedPathPrefixes.Add("/Views/Orders/");
        });
    }
}
```

在宿主注册服务时调用 `ViewConfig.EnableOrderViews(services)`。路径按目录边界区分大小写，须为 `.cshtml`。启用后，空前缀列表不附加目录限制，只有空白项的列表则拒绝所有目录。用[路径及控制器测试](../../test/Abp.AspNetCore.Tests/Tests/AbpAppViewController_Tests.cs)和[嵌入视图测试](../../test/Abp.AspNetCore.Tests/Tests/EmbeddedRazorView_Tests.cs)核对。

## Webhook 投递

[默认发送器](../../src/Abp/Webhooks/DefaultWebhookSender.cs)和 ASP.NET Core [具名客户端的默认注册](../../src/Abp.AspNetCore/AspNetCore/AbpServiceCollectionExtensions.cs)都使用[出站处理器](../../src/Abp/Webhooks/WebhookOutboundHttpHandler.cs)。

- 订阅地址应为直接可达的公开 HTTP 或 HTTPS 终点。需要代理、指向非公开地址，或解析结果混合公开与非公开地址时，默认发送器拒绝投递。
- 重定向响应不会自动触发下一跳投递。接收方更换地址时更新订阅，检查投递记录中的状态、失败重试和租户归属。
- 应用显式设置的主处理器会保留。此时单独验证自定义传输行为，尤其要区分替换主处理器与追加委托处理器。

对应测试见[默认发送器](../../test/Abp.Tests/Webhooks/WebhookOutboundProtection_Tests.cs)和[具名客户端](../../test/Abp.AspNetCore.Tests/Tests/WebhookNamedClient_Tests.cs)。回环测试环境设置见[完整测试流程](../next-major-build.md)。

## HangFire 与测试支持

经典 HangFire、ASP.NET Core 集成和测试基类都是已有工程。这里新增的是单独制包和验证路径。

| 目标 | 选择 |
| --- | --- |
| ASP.NET Core 宿主 | [Du.Abp.HangFire.AspNetCore](../../src/Abp.HangFire.AspNetCore/) |
| 经典作业激活器 `HangfireIocJobActivator` | [Du.Abp.HangFire](../../src/Abp.HangFire/) |
| 使用 `AbpIntegratedTestBase` 的测试工程 | [Du.Abp.TestBase](../../src/Abp.TestBase/) |

两种 HangFire 集成包含同名公共类型，同一入口只选一套。用[独立制包说明](../../nupkg/README.test-support.md)和[组合消费测试](../../test/Unified.TestSupport.PackageConsumer/)核对。周期任务、锁和服务池另见[通用扩展](added-libraries.md#通用扩展)。

## 其他兼容性调整

- [Redis 在线客户端存储](../../src/Abp.RedisCache/Runtime/Caching/Redis/RealTime/RedisOnlineClientStore.cs)在反序列化前显式将散列值转为字符串。升级后用已有在线客户端数据验证集合读取。
- [Web Resources](../../src/Abp.Web.Resources/Abp.Web.Resources.csproj) 工程保留 `net9.0`。浏览器脚本和声明的源文件位于[框架资源目录](../../src/Abp.Web.Resources/Abp/Framework/)。npm 的包装清单由协调仓的独立子模块提供，见[资源制备说明](https://github.com/dusdong/du.aspnetboilerplate/blob/main/docs/maintenance/dapper-web-resources.md)。有定制脚本的应用需核对实际加载路径、租户 Cookie 和登录流程。
