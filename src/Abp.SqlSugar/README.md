# Du.Abp.SqlSugar

这是经典 ASP.NET Boilerplate 的可选 SqlSugar 模块。引用 `Du.Abp.SqlSugar` 后在应用模块声明 `DependsOn(typeof(AbpSqlSugarModule))`。现有程序集和命名空间均为 `Abp.SqlSugar`。分页和下拉选项继续使用 `Abp.Extension.dll` 中的公开类型。

首轮 `0.1.0-preview.2` 和 Plastic `0.2.0-preview.2` 均针对 net10.0，使用 Du 10.5.4 和各自同批的 `Du.Abp.Extension`。开发机须从候选目录还原 Extension，待公开发行后再使用公开源。配置项、仓储注册和查询过滤器见本目录源码。

移植基线为 AbpCore 提交 `4611ad11d418f85950b9f3a6b0999f35249bfa0e` 中的编译单元。历史提交 `2098be8` 引入过 Blog.Core 实现；`1b34b5f` 替换了旧实现。本目录取自替换后的版本。按当前文件逐行溯源，旧导入仅留下两个 ABP using 指令、空行和花括号。历史部署示例不属于包输入。[历史参考项目](https://github.com/anjoy8/Blog.Core)

Plastic 使用 AbpCore `8b8cef1ba7cbb37f6e648e1d95be82a0a435cad1`。其中模块 C# 文件与上述首次移植输入的 Git blob 相同，Plastic 工程使用 SqlSugarCore 5.1.4.216 和 SQLitePCLRaw.bundle_e_sqlite3 3.0.5。以 `-p:PlasticFrameworkCandidate=true` 构建对应候选。Plastic 实际 Host 和测试在无框架源码的检出中消费本程序集，完整快速测试 258 项通过。
