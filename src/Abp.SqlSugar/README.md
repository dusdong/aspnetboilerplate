# Du.Abp.SqlSugar

本包为经典 ASP.NET Boilerplate 提供 SqlSugar 仓储和工作单元集成。程序集及模块命名空间为 `Abp.SqlSugar`。在应用模块声明 `[DependsOn(typeof(AbpSqlSugarModule))]`。分页和下拉选项类型来自 `Abp.Extension.dll`。

## 注册与验证

1. 优先由应用注册 `ISqlSugarDbContextProvider` 提供上下文及实体信息。没有这类提供者时，模块尝试通过 `ISecondaryOrmRegistrar` 获取实体信息。
2. 用 `Configuration.Modules.AbpSqlSugar()` 配置过滤和审计。软删除与多租户过滤默认开启。
3. 在实际数据库上确认客户端沿用当前连接与事务，检查命令超时和回滚。仓库内的 SQLite 示例见 `test/FrameworkExtensions.PackageConsumer/Program.cs`。

10.6 统一构建需要同批 `Du.Abp.Extension`。构建说明见 `nupkg/README.unified-extensions.md`。

内部准备的 Mit14 三库批使用 SqlSugarCoreNoDrive，随包依赖仅引入 SQL Server、PostgreSQL 与 SQLite 驱动。工厂沿用原约定，配置为默认 SqlServer 时按连接类型推断，其他配置优先。NpgsqlConnection 会识别为 PostgreSQL。其他提供程序需另行评估驱动和适配，不在此批验证范围。仅扫描应用和模块程序集，遍历 SqlSugar 程序集全部类型或方法签名可能因缺少未选驱动而失败。

## 来源

历史提交 `2098be8` 引入过 Blog.Core 实现。`1b34b5f` 替换了旧实现。本目录取自替换后的版本。按当前文件逐行溯源，旧导入仅留下两个 ABP using 指令、空行和花括号。历史部署示例不属于包输入。[历史参考项目](https://github.com/anjoy8/Blog.Core)
