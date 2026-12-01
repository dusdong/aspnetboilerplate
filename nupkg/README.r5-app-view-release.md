# Du.Abp.AspNetCore @VERSION@

仅更新使用公开 R5 包组合的 Web 项目中的 `Du.Abp.AspNetCore`。以下命令使用 nuget.org。包提供 `net9.0` 和 `net10.0` 资产，新装使用 `net10.0`。

```sh
dotnet add package Du.Abp.AspNetCore --version @VERSION@ --source https://api.nuget.org/v3/index.json
```

模板的包引用位于 Web.Core 项目。需要锁定本版本时，使用精确范围 `[@VERSION@]`。

## 应用视图加载

`/AbpAppView/Load` 默认关闭并返回 HTTP 404。仍需要加载旧 AngularJS 本地 Razor 视图的宿主，可在服务注册期间显式启用，并将允许目录设为实际存放这些视图的目录。

```csharp
using Abp.AspNetCore.Configuration;
using Microsoft.Extensions.DependencyInjection;

services.Configure<AbpAppViewOptions>(options =>
{
    options.IsAppViewLoadingEnabled = true;
    options.AppViewAllowedPathPrefixes.Add("~/Views/LegacyApp");
});
```

前缀以目录为边界，区分大小写。启用后验证允许目录中的正常 `.cshtml` 可加载，其他目录中的正常视图返回 404。采用 `appsettings.json` 时需要由宿主显式绑定选项。

[安装、视图保护与回退指南](https://github.com/dusdong/du.aspnetboilerplate/blob/main/docs/maintenance/r5-app-view-protection.md) · [维护仓库](https://github.com/dusdong/aspnetboilerplate/issues)

原项目由 Volosoft 和其他贡献者开发。原始 MIT 许可与版权声明见包内 `LICENSE.md`。[上游源码](https://github.com/aspnetboilerplate/aspnetboilerplate)
