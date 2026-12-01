# Du.Abp.AspNetCore 应用视图保护本地候选

此候选沿用公开 R5 的依赖范围，使用已登记的 `Du.Abp.Web.Common 10.5.1` 和 `Du.Abp 10.5.1` 构建。应用视图加载默认关闭。需要旧 AngularJS 正常视图的宿主可通过 `services.Configure<AbpAppViewOptions>(...)` 显式启用，并设置允许的本地视图目录。

从框架根目录使用 `dotnet pack src/Abp.AspNetCore/Abp.AspNetCore.csproj -c Release -p:DuR5AppViewPack=true -p:DuR5AppViewPackageVersion=<本地预发行版本> -o <独立输出目录>` 制作主包和符号包。向 NuGet 提供已核对的沿用包源及第三方包源。候选的基点、工作树补丁与归档摘要随验收回执保存。

原项目由 Volosoft 和其他贡献者开发。原始 MIT 许可与版权声明见包内 `LICENSE.md`。[上游源码](https://github.com/aspnetboilerplate/aspnetboilerplate)
