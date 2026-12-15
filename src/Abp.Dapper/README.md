# 10.6 Dapper 仓储

经典仓的 `src/Abp.Dapper` 直接承接业务仓储、SQL 辅助方法、分页和存储过程。`src/DapperExtensions` 提供独立映射、谓词、动态表名和方言。两个项目都在 `Abp.sln` 中。本地候选采用 .NET 10，版本由 [dapper.props](../../nupkg/dapper.props) 固定。

| 需要的能力 | 直接引用的 NuGet 包 | 保持的调用方式 |
| --- | --- | --- |
| 经典仓储和 EF 集成 | `Du.Abp.Dapper` | `Abp.Dapper.dll`、`Abp.Dapper`、`Abp.Dapper_Extensions` |
| 独立映射与动态表名 | `Du.DapperExtensions` | `DapperExtensions.dll`、`DapperExtensions.Mapper` |
| 业务仓储同时使用独立映射 | 同批两个包 | 通过 `DapperExtensions.DapperExtensions` 配置映射 |

移除上游 `Abp.Dapper` 包引用和重复的项目、裸 DLL 引用。只引用仓储包时，独立映射作为运行时依赖交付。隐藏它的传递编译引用，避免全局 `DapperExtensions` 命名空间遮蔽经典同名静态类。同时直接使用两套映射 API 时，给静态类设置不同的 C# 别名。

## 兼容范围

经典基线为 `527c2453f740bda76df9d253248af20c92315b44`。保留经典仓储的接口、虚方法、过滤器返回类型和映射入口。经典扩展仍为直接调用者提供原 API。仓储将经典表映射和条件传递给独立引擎，同步与异步使用同一份方言配置。列表和分页结果在工作单元内读取完成。显式标识列写入只适用于 SQL Server，插入失败时也在同一连接上关闭开关。

第三方自定义仓储仍可只实现经典契约。新增的 SQL 辅助操作由内置仓储实现。自行实现接口时，对未提供的扩展调用会明确报错。业务基类的 `GetConnection`、带超时的 `Execute`、五参数 `ExecuteAsync` 和显式标识列 `Insert` 保留原调用入口，转交给内置仓储的经典虚方法。

对直接实现早期业务版接口或继承其抽象基类的自定义仓储，须检查三参数 `Execute`、`ExecuteAsync` 及单参数 `Insert`、`InsertAndGetId`。自定义过滤器和执行器若曾返回独立映射包的谓词，须改用 `Abp.Dapper_Extensions.Predicate` 的对应类型并重编。同名方法仅返回类型不同，无法直接合并为两个 C# 重载。自定义方言、字段映射和序列主键需要逐项验证，当前桥接只处理已登记方言和属性映射。

## 构建与验证

默认源码构建可直接从仓库根运行 `dotnet test test/Abp.Dapper.Tests -c Release` 和 `dotnet test test/Abp.EntityFrameworkCore.Dapper.Tests -c Release`。解决方案包含 `Abp.Extension` 并复用其分页类型。默认编译不产生扩展包。

使用 10.6 统一模式时，先准备同批映射依赖，再从仓库根运行以下命令。

```sh
set -- -p:DuUnified=true -p:DuUnifiedFrameworkVersion=10.6.0-preview.1.unified.20261215.1 \
  -p:DuUnifiedExtensionVersion=0.2.0-preview.unified.20261215.6 \
  -p:DuUnifiedEngineVersion=16.2.0-unified.20261215.2 \
  -p:DuUnifiedCollectionVersion=13.0.0-unified.20261215.1
dotnet test test/Abp.Dapper.Tests -c Release "$@"
dotnet test test/Abp.EntityFrameworkCore.Dapper.Tests -c Release "$@"
```

制包使用独立目录和仅包含已核输入的 NuGet 源。对两个工程的 restore 与 pack 都传 `-p:DuDapperPack=true`，先制备独立映射，再制备仓储。仓储精确引用 `Du.Abp`、`Du.Abp.Extension` 和同批 `Du.DapperExtensions`。旧的 `DuDapperCandidate` 开关已停用。用 [Dapper.Package](../../test/Dapper.Package) 检查业务调用，用 [Dapper.Package.Tests](../../test/Dapper.Package.Tests) 独立验证仓储包、事务和经典映射。SQL Server 实测仅使用隔离容器，向消费者传入 `--sql-server` 并从标准输入提供一次性口令。
