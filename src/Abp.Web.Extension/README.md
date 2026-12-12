# Du.Abp.Web.Extension

可选 ASP.NET Core 模块提供控制器基类、命名空间路由、日期绑定和 JSON 异常响应。安装同批的 `Du.Abp.Web.Extension` 后，在消费模块中引用 `AbpWebExtensionModule`。CLR 程序集名为 `Abp.Web.Extension`。

首次输入为 AbpCore `4611ad11d418f85950b9f3a6b0999f35249bfa0e` 的 Web 扩展。Plastic 的 `8b8cef1ba7cbb37f6e648e1d95be82a0a435cad1` 中六个 C# 文件与首次输入相同，工程改用中央版本。控制器与路由约定沿用输入中的来源说明，日期绑定及异常响应按原行为在经典仓实现。首轮包消费测试覆盖时间戳、可空日期及 HTTP 500 JSON 返回。

Plastic 使用 `-p:PlasticFrameworkCandidate=true` 制作 `0.2.0-preview.2`，精确引用同批 Extension。在无框架源码的 Plastic 消费检出中通过完整 258 项快速测试。
