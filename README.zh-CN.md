# ASP.NET Boilerplate · Du

[English](README.md) · **简体中文** · [文档导航](doc/README.md) · [发行与安装](https://github.com/dusdong/du.aspnetboilerplate/releases)

本仓独立维护**经典 ASP.NET Boilerplate**，为使用 ASP.NET Core 和 EF Core 的应用提供框架、Module Zero、可选扩展及配套测试。[Du 发行协调仓](https://github.com/dusdong/du.aspnetboilerplate)负责跨仓版本组合和 `Du.*` 包发行。

例如，应用把原仓储包换成 `Du.Abp.Dapper` 后，可以保留 `using Abp.Dapper;`，程序集仍为 `Abp.Dapper.dll`。自行实现仓储或过滤器的项目，先看[迁移说明](src/Abp.Dapper/README.md)。

## 从哪里开始

| 目标 | 建议入口 |
| --- | --- |
| 维护已部署的应用 | 使用 [v10.5.4 稳定组合](https://github.com/dusdong/du.aspnetboilerplate/blob/main/docs/maintenance/r5-public-install.md)。各包版本并不相同。 |
| 在 .NET 10 上试用公开预览 | 按 [10.6.0-preview.1 安装指南](https://github.com/dusdong/du.aspnetboilerplate/blob/main/docs/maintenance/framework-10.6-preview-public.md)选择直接依赖。该批 11 个框架包仅提供 `net10.0`。 |
| 接入本分支的扩展 | 先看[选包指南](doc/du/package-guide.md)。统一构建和 Dapper 包按本地候选管理，需要同批输入。 |
| 了解经典 ABP | 从[模块系统](doc/WebSite/Module-System.md)、[分层架构](doc/WebSite/NLayer-Architecture.md)、[多租户](doc/WebSite/Multi-Tenancy.md)和 [Module Zero](doc/WebSite/Zero/Overall.md)入手。 |

替换包时，删除对应的原包引用，保留原有程序集名和命名空间。检查传递依赖中是否仍有其他包提供同名 DLL。[经典手册](doc/WebSite/Document-Index.md)中的安装示例沿用上游包名。

## 新增库与功能

| 需求 | 包与接入入口 |
| --- | --- |
| 强类型设置、分页、通用映射、后台工作者 | [Du.Abp.Extension](src/Abp.Extension/AbpExtensionModule.cs) · `AbpExtensionModule` |
| MVC 路由约定、日期绑定、JSON 异常响应 | [Du.Abp.Web.Extension](src/Abp.Web.Extension/) · `AbpWebExtensionModule` |
| SqlSugar 仓储与工作单元集成 | [Du.Abp.SqlSugar](src/Abp.SqlSugar/) · `AbpSqlSugarModule` |
| 基础设施设置、权限、本地化和应用服务 | [Du.Abp.Infrastructure](src/Abp.Infrastructure/AbpInfrastructureModule.cs) · `AbpInfrastructureModule` |
| 结构化日志和请求上下文 | [Du.Abp.Serilog](src/Abp.Serilog/Logging.cs) · `SerilogConfigurer.Configure` |
| 分布式追踪与指标 | [Du.Abp.OpenTelemetry](src/Abp.OpenTelemetry/Setup.cs) · `AddOpenTelemetrySetup` |
| 独立 Dapper 映射、谓词和 SQL 方言 | [Du.DapperExtensions](src/DapperExtensions/) · 使用其公开 API 时直接引用 |

[新增库指南](doc/du/added-libraries.md)介绍注册方式和启用后的行为。

## 经典库的增强与行为变化

- **Dapper** 保留经典仓储和 EF 集成，增加 SQL 辅助方法、分页和存储过程支持。[两套映射 API 如何选](src/Abp.Dapper/README.md)
- **EF Core** 在查询编译时关联当前上下文。升级时核对依赖租户或软删除过滤器的显式编译查询，以及 EF Core 10 批量更新签名。[过滤回归](test/Abp.EntityFrameworkCore.Tests/Tests/CompiledQueryFilter_Tests.cs)
- **AutoMapper** 两代引擎共用一个 [ABP 适配器](src/Abp.AutoMapper/)。包名为 `Du.Abp.AutoMapper`，应用保留 `using Abp.AutoMapper;`。[构建与依赖选择](nupkg/README.adapter.md)
- **ASP.NET Core 与 Webhook** 默认关闭旧版 Razor 应用视图加载，并限制 Webhook 出站请求。升级时核对[视图配置](src/Abp.AspNetCore/AspNetCore/Configuration/AbpAppViewOptions.cs)和[投递测试](test/Abp.Tests/Webhooks/WebhookOutboundProtection_Tests.cs)。

按[原库变更与升级检查](doc/du/framework-changes.md)逐项核对调用代码、配置和回归用例。

## 从源码构建

使用 [global.json](global.json) 固定的 SDK，在本仓根目录运行。

```sh
dotnet --version
dotnet restore Abp.sln -p:Configuration=Release -p:GeneratePackageOnBuild=false
dotnet build Abp.sln -c Release --no-restore -p:GeneratePackageOnBuild=false
dotnet test test/Abp.Dapper.Tests -c Release --no-build --no-restore
dotnet test test/Abp.EntityFrameworkCore.Dapper.Tests -c Release --no-build --no-restore
dotnet test test/Abp.EntityFrameworkCore.Tests -c Release --no-build --no-restore
```

这组命令构建默认解决方案，运行三个数据访问测试项目。可选工程和实包消费测试有[独立入口](doc/du/package-guide.md)。平台要求、完整测试流程和结果核对见[构建与测试](doc/next-major-build.md)。

## 项目与社区

[上游经典开源项目](https://aspnetboilerplate.com/endofsupport)的维护支持于 2026 年 5 月 12 日结束。Du 独立维护本分支。[ABP Framework](https://abp.io/) 是另一个项目，[ASP.NET Zero](https://aspnetzero.com/future) 另有产品支持政策。

[在协调仓反馈问题](https://github.com/dusdong/du.aspnetboilerplate/issues) · [上游贡献指南](CONTRIBUTING.md) · [行为准则](https://dotnetfoundation.org/code-of-conduct) · [MIT 许可](LICENSE.md)
