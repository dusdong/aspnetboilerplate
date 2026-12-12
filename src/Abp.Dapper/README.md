# Abp.Dapper 本地兼容候选

独立候选使用 `Du.Abp.Dapper` 作为包名，保留 `Abp.Dapper.dll` 及原仓储类型。使用下列命令在经典仓根目录打包，底座固定为 `Du.Abp 10.5.4`。

```sh
dotnet pack src/Abp.Dapper -c Release -p:DuDapperCandidate=true -p:PackageVersion=0.2.0-preview.4 -o ./artifacts/dapper-feed
```

`0.2.0-preview.3` 增加了 `IDapperRepository<TEntity, TPrimaryKey>` 的五参 `ExecuteAsync(string, object, CommandType?, int?, CancellationToken)` 和双参 `Insert(TEntity, bool)`。异步命令将取消令牌传给数据库驱动，显式超时优先，传入 `null` 时采用具体仓储的 `Timeout`。旧的三参执行方法、四参异步取消方法及单参插入方法继续可用。

传入 `true` 时，框架仓储按映射列和参数在工作单元的 SQL Server 连接、事务内显式写入标识值。启用后会在插入完成或失败时关闭 `IDENTITY_INSERT`。传入 `false` 时调用原有单参插入，包括标识回填。自定义仓储可通过实现新增重载提供显式超时及标识列支持，已有接口实现仍可使用原有成员。基于其他方言的应用只应使用普通插入。

net10.0 组件回归使用以下入口。

```sh
dotnet test test/Abp.Dapper.Tests -c Release
dotnet test test/Abp.EntityFrameworkCore.Dapper.Tests -c Release
```

Plastic 在固定的 AbpCore 输入 `8b8cef1` 上预编译旧调用 DLL。使用新缓存还原 `0.2.0-preview.3`，同一 DLL 在 SQL Server 2022 实际运行了四参同步执行、五参异步执行和双参显式标识插入。验收另覆盖重复键错误后的连接状态、普通插入的标识回填、事务回滚。独立的 `DapperExtensions.dll` 由对应生产者维护；这里验收的经典包与其分别提供程序集。

在 `.3` 上，使用 Plastic 默认参数编译的 `repository.ExecuteAsync("select 1")` 会触发 `MissingMethodException`。旧编译器把省略的参数直接写进调用，因此该 DLL 请求的实际签名是 `ExecuteAsync(string, object, CommandType?, int? commandTimeout)`。`.4` 在仓储接口及默认实现上补齐这个方法，并用 `CancellationToken.None` 转发到五参实现。四个实参在新声明中均为必填。使用本仓 SDK 10.0.405 编译时，三参方法和显式令牌调用保持原解析，第四参为无类型 `default` 时也保持原取消令牌重载。传入整数、`null` 或 `(int?)null` 时选择超时重载。

该省参旧调用 DLL 原封不动地在 `.4` 上执行了 SQL Server 2022 查询。`.3` 的独立 SQLite 分表查询和 SQL Server 标识插入、失败清理及回滚用例同时通过。`.4` 的经典 Dapper 组件测试通过 13 项，EF Core Dapper 通过 18 项。这里验证的是列出的接口调用。分页与分段取数、独立 DapperExtensions 的其他 API，以及直接绑定 Plastic 具体类或基类的调用均需要单独核验。Plastic 的正常 Host 依赖图不含这两个 Dapper 组件。
