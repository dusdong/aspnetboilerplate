# Du.Abp.Infrastructure

本包由需要设置、后台任务和升级服务的宿主显式启用。模块注册 EF Core DbContext、权限、本地化资源和应用服务控制器，并沿用现有的实体历史设置。消费方声明 `DependsOn(typeof(AbpInfrastructureModule))` 后，应提供 ASP.NET Core 的服务注册与连接配置。

首次移植输入为 AbpCore 的 `4611ad11d418f85950b9f3a6b0999f35249bfa0e`。现有程序集为 `Abp.Infrastructure`，资源前缀为 `Abp.Localization.Infrastructure`。目前需从同批本地源取得 Du.Abp.Extension。

DbContext 的现有连接或连接字符串两种注册路径也见公开的 module-zero-core-template，包括 `AbpProjectNameEntityFrameworkModule.cs` 和 `AbpProjectNameDbContextConfigurer.cs`。相应 MIT 许可见随包的 `licenses/ModuleZeroTemplate.LICENSE`。[经典 Module Zero 模板](https://github.com/aspnetboilerplate/module-zero-core-template)

Plastic 消费基线为 AbpCore `8b8cef1ba7cbb37f6e648e1d95be82a0a435cad1`。模块 C# 与首次输入相同，DbContext 注册仍采用上述公开模板的 MIT 来源。Plastic 批次 `0.2.0-preview.2` 固定 EF SQL Server 10.0.10 并精确依赖同批 SqlSugar 与 Extension。以 `-p:PlasticFrameworkCandidate=true` 构建，在缺少框架源码的 Plastic 消费检出中通过完整 258 项快速测试。
