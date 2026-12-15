# Du.Abp.Web.Extension

本包提供 ASP.NET Core 控制器基类、命名空间路由、日期绑定和 JSON 异常响应。程序集名为 `Abp.Web.Extension`。在应用模块声明 `[DependsOn(typeof(AbpWebExtensionModule))]`，再按宿主需要选择 MVC 组件。

- `NamespaceRoutingConvention` 使用控制器命名空间中 `.Controllers` 之后的部分替换路由模板里的 `/[namespace]`，把点号转换为斜杠。
- `MyDateTimeModelBinderProvider` 处理 `DateTime` 及其可空类型，数字按 Unix 毫秒解释并转换到宿主本地时区。
- `HandleJsonExceptionAttribute` 返回 HTTP 500 和异常消息的 JSON 字符串。启用前核对客户端错误格式及可返回的信息。

10.6 统一构建需要同批 `Du.Abp.Extension`。仓库内的构建说明见 `nupkg/README.unified-extensions.md`。

## 来源与验证

控制器与路由约定沿用源码中的来源说明。日期绑定及异常响应按原行为在经典仓实现。包消费测试覆盖时间戳、可空日期及 HTTP 500 JSON 返回。
