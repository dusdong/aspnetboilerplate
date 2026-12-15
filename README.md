# ASP.NET Boilerplate · Du

**English** · [简体中文](README.zh-CN.md) · [Documentation](doc/README.md) · [Releases and installation](https://github.com/dusdong/du.aspnetboilerplate/releases)

This repository maintains **classic ASP.NET Boilerplate** for applications built on ASP.NET Core and EF Core. It contains the framework, Module Zero, optional libraries and their tests. The [Du release repository](https://github.com/dusdong/du.aspnetboilerplate) coordinates versions across repositories and publishes the `Du.*` packages.

For example, an application can replace the original Dapper package with `Du.Abp.Dapper` and keep `using Abp.Dapper;`. The assembly remains `Abp.Dapper.dll`. Check the [migration notes](src/Abp.Dapper/README.md) before switching custom repositories or filters.

## Choose a starting point

| Goal | Where to start |
| --- | --- |
| Maintain a deployed application | Use the [v10.5.4 stable combination](https://github.com/dusdong/du.aspnetboilerplate/blob/main/docs/maintenance/r5-public-install.md). Its packages have different version numbers. |
| Try the public .NET 10 preview | Follow the [10.6.0-preview.1 installation guide](https://github.com/dusdong/du.aspnetboilerplate/blob/main/docs/maintenance/framework-10.6-preview-public.md). This release contains 11 framework packages targeting `net10.0`. |
| Use the extensions in this branch | Start with the [package guide](doc/du/package-guide.md). The unified builds and Dapper packages described here are local candidates. They require matching inputs. |
| Learn classic ABP | Read about [modules](doc/WebSite/Module-System.md), [layered architecture](doc/WebSite/NLayer-Architecture.md), [multi-tenancy](doc/WebSite/Multi-Tenancy.md) and [Module Zero](doc/WebSite/Zero/Overall.md). |

Replace the original package reference when adopting its Du equivalent. Keep the existing CLR names. Check transitive references for duplicate providers of the same DLL. The [classic manual](doc/WebSite/Document-Index.md) uses upstream package names throughout.

## Libraries added in this fork

| Capability | Package and entry point |
| --- | --- |
| Typed settings, paging, common mappings and background workers | [Du.Abp.Extension](src/Abp.Extension/AbpExtensionModule.cs) · `AbpExtensionModule` |
| MVC conventions, date binding and JSON error handling | [Du.Abp.Web.Extension](src/Abp.Web.Extension/) · `AbpWebExtensionModule` |
| SqlSugar repositories and unit of work integration | [Du.Abp.SqlSugar](src/Abp.SqlSugar/) · `AbpSqlSugarModule` |
| Infrastructure settings, permissions, localization and application services | [Du.Abp.Infrastructure](src/Abp.Infrastructure/AbpInfrastructureModule.cs) · `AbpInfrastructureModule` |
| Structured logging and request context | [Du.Abp.Serilog](src/Abp.Serilog/Logging.cs) · `SerilogConfigurer.Configure` |
| Tracing and metrics | [Du.Abp.OpenTelemetry](src/Abp.OpenTelemetry/Setup.cs) · `AddOpenTelemetrySetup` |
| Standalone Dapper mappings, predicates and SQL dialects | [Du.DapperExtensions](src/DapperExtensions/) · reference directly when using its API |

The [library guide](doc/du/added-libraries.md) covers registration and side effects.

## Changes to classic behavior

- **Dapper** combines the classic repository and EF integration with additional SQL helpers, paging and stored procedures. [Choosing the two mapping APIs](src/Abp.Dapper/README.md)
- **EF Core** scopes query compilation to the active context. Review explicit compiled queries that rely on tenant or soft-delete filters, and check the EF Core 10 batch update signature. [Filter tests](test/Abp.EntityFrameworkCore.Tests/Tests/CompiledQueryFilter_Tests.cs)
- **AutoMapper** uses one [ABP adapter](src/Abp.AutoMapper/) for both engine generations. Its NuGet ID is `Du.Abp.AutoMapper`. Existing code keeps `using Abp.AutoMapper;`. [Build and dependency options](nupkg/README.adapter.md)
- **ASP.NET Core and Webhooks** disable the old Razor app-view loader by default and restrict outgoing webhook requests. Check [view loading](src/Abp.AspNetCore/AspNetCore/Configuration/AbpAppViewOptions.cs) and [delivery tests](test/Abp.Tests/Webhooks/WebhookOutboundProtection_Tests.cs) during upgrades.

See the [upgrade checklist](doc/du/framework-changes.md) for examples and compatibility tests. The detailed Du guides are in Simplified Chinese.

## Build from source

Use the SDK pinned in [global.json](global.json) and run these commands from this repository's root.

```sh
dotnet --version
dotnet restore Abp.sln -p:Configuration=Release -p:GeneratePackageOnBuild=false
dotnet build Abp.sln -c Release --no-restore -p:GeneratePackageOnBuild=false
dotnet test test/Abp.Dapper.Tests -c Release --no-build --no-restore
dotnet test test/Abp.EntityFrameworkCore.Dapper.Tests -c Release --no-build --no-restore
dotnet test test/Abp.EntityFrameworkCore.Tests -c Release --no-build --no-restore
```

These commands build the default solution and test three data-access projects. Optional projects and package consumers have [separate build instructions](doc/du/package-guide.md). See the [full test procedure](doc/next-major-build.md) for platform requirements and result checks.

## Project and community

[Upstream support for classic ABP](https://aspnetboilerplate.com/endofsupport) ended on May 12, 2026. Du maintains this fork independently. [ABP Framework](https://abp.io/) is a separate project. [ASP.NET Zero](https://aspnetzero.com/future) has its own support policy.

[Report an issue](https://github.com/dusdong/du.aspnetboilerplate/issues) · [Upstream contribution guide](CONTRIBUTING.md) · [Code of conduct](https://dotnetfoundation.org/code-of-conduct) · [MIT license](LICENSE.md)
