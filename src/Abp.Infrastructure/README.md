# Du.Abp.Infrastructure

本包为需要应用设置、用户偏好、作业日志和版本检查的 ASP.NET Core 宿主提供基础设施服务。在应用模块声明 `[DependsOn(typeof(AbpInfrastructureModule))]`，并提供宿主服务和数据库配置。

## 启用前检查

- 模块依赖 EF Core 和 SqlSugar。默认按现有连接或连接字符串注册 SQL Server 的 `AbpInfrastructureDbContext`。
- `PreInitialize` 将 `Configuration.EntityHistory.IsEnabled` 设为 `false`。设置 `SkipDbContextRegistration` 只能跳过上下文注册，仍要核对实体历史最终值。
- 模块注册设置、权限、本地化资源，并以 `infrastructure` 为模块名生成应用服务控制器。检查生成路由和宿主权限配置。

10.6 统一构建需要同批扩展和 SqlSugar。仓库内的构建说明见 `nupkg/README.unified-extensions.md`。

## 资源与许可

程序集为 `Abp.Infrastructure`，资源前缀为 `Abp.Localization.Infrastructure`。

DbContext 的现有连接或连接字符串两种注册路径也见公开的 module-zero-core-template，包括 `AbpProjectNameEntityFrameworkModule.cs` 和 `AbpProjectNameDbContextConfigurer.cs`。相应 MIT 许可见随包的 `licenses/ModuleZeroTemplate.LICENSE`。[经典 Module Zero 模板](https://github.com/aspnetboilerplate/module-zero-core-template)
