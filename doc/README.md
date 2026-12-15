# 经典 ASP.NET Boilerplate 文档

[English overview](../README.md) · [中文首页](../README.zh-CN.md) · [Classic ABP manual](WebSite/Document-Index.md)

本仓维护经典框架及其扩展。接入现有应用，先选定包组合，再查看模块注册和迁移差异。开发框架本身，可直接从[源码构建](next-major-build.md)开始。

## Du 维护指南

| 要解决的问题 | 入口 |
| --- | --- |
| 哪些库可以直接安装，哪些需要同批本地包？ | [选包、构建与实包验证](du/package-guide.md) |
| 自动设置、分页、后台作业和 MVC 扩展分别在哪里？ | [通用扩展](du/added-libraries.md#通用扩展) · [Web 扩展](du/added-libraries.md#web-扩展) |
| 如何让 SqlSugar 使用当前事务？启用基础设施模块会改变什么？ | [SqlSugar 仓储](du/added-libraries.md#sqlsugar-仓储) · [基础设施模块](du/added-libraries.md#基础设施模块) |
| 只想接日志，或只想接追踪与指标，如何组合？ | [日志与遥测](du/added-libraries.md#日志与遥测) · [OTLP 接线](../nupkg/observability.md#otlp-接线) |
| 使用经典 Dapper 仓储，是否需要直接引用独立映射包？ | [两包选择](du/added-libraries.md#独立-dapper-映射) · [仓储迁移](du/framework-changes.md#dapper-仓储) |
| 升级时要检查哪些查询、映射、视图和回调？ | [原库变更与升级检查](du/framework-changes.md) |
| 如何验证可选工程和解外消费者？ | [按组件验证](du/package-guide.md#按组件验证) · [完整解决方案及 Windows 验证](next-major-build.md) |

### 文档如何划分

新增和增强以[经典仓 10.5.1 源码基线](https://github.com/dusdong/aspnetboilerplate/commit/6c4580c5e7ea41154696c071a53fd200059a768b)为参照，依据是 `src/` 下的项目、实现和配套测试。新增的独立工程归入[新增库](du/added-libraries.md)，已有工程的行为变化归入[原库变更](du/framework-changes.md)。例如，`DapperExtensions` 是新增工程，`Abp.Dapper` 是已有仓储的替换与增强。

同一个包可能有多套构建方式。核对已发布版本请使用[发行协调仓](https://github.com/dusdong/du.aspnetboilerplate/releases)的相应版本说明。核对当前分支请以项目文件和构建条件为准。复验历史批次需使用该批的提交、工具和依赖版本。

## 经典手册

[WebSite 目录](WebSite/Document-Index.md)保留上游手册、示例和当时的包名。阅读设计概念时可从下表进入。使用本仓时，包名、默认行为和目标框架请对照上面的 Du 指南。

| 主题 | 参考章节 |
| --- | --- |
| 架构与模块 | [框架介绍](WebSite/Introduction.md) · [分层架构](WebSite/NLayer-Architecture.md) · [模块](WebSite/Module-System.md) · [依赖注入](WebSite/Dependency-Injection.md) |
| 数据访问 | [工作单元](WebSite/Unit-Of-Work.md) · [数据过滤](WebSite/Data-Filters.md) · [EF Core](WebSite/Entity-Framework-Core.md) · [Dapper](WebSite/Dapper-Integration.md) |
| 应用开发 | [应用服务](WebSite/Application-Services.md) · [对象映射](WebSite/Object-To-Object-Mapping.md) · [设置](WebSite/Setting-Management.md) · [后台工作者](WebSite/Background-Jobs-And-Workers.md) |
| Module Zero | [概览](WebSite/Zero/Overall.md) · [用户](WebSite/Zero/User-Management.md) · [角色](WebSite/Zero/Role-Management.md) · [租户](WebSite/Zero/Tenant-Management.md) |
| 宿主与前端 | [ASP.NET Core](WebSite/AspNet-Core.md) · [JavaScript API](WebSite/Javascript-API.md) · [Webhook](WebSite/Webhook-System.md) |

## 维护文档

- 新增工程时，在两份首页和新增库指南中写明包名、程序集、注册方式、依赖和验证入口。仅变更打包规则时更新选包指南。
- 修改既有行为时，在原库变更页说明受影响的调用、默认值、升级动作和对应测试。保留历史指南的版本边界。
- 组件源码使用本仓相对链接。跨仓发行说明使用完整链接，便于独立克隆后查阅。
