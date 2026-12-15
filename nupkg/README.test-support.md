# 10.6 经典 HangFire 与 TestBase 本地候选

在无模板、无产品源码的环境中运行。沿用 [集成制包规则](README.integrations.md)和已验的 [Du.Abp 基础包](README.base.md)。本入口独立选批，保留原有十件集成与观测清单。仅供本地验证。

| 组件 | 直接依赖 | 使用场景 |
| --- | --- | --- |
| Du.Abp.HangFire | 精确 Du.Abp、Hangfire.Core 1.8.24 | 用 HangfireIocJobActivator 激活容器中的作业 |
| Du.Abp.TestBase | 精确 Du.Abp | 从 AbpIntegratedTestBase 启动测试模块和测试会话 |

二者均保留 Abp 根命名空间、原程序集名及 10.5.1.0 程序集版本。ASP.NET Core 宿主仍使用 Du.Abp.HangFire.AspNetCore。它与经典 HangFire 有同名公共类型，需要分别消费。

## 制备

使用 SDK 10.0.405、.NET 10.0.16、Python 3.11 以上。先按基础包说明在独立用户、临时目录及缓存中准备材料。所有路径使用无链接绝对路径。执行前从交接记录独立核对工具和输入清单摘要，选择尚未使用的版本。在经典仓 dev 上用已经提交的生产源码，制包脚本及其工作树差异单独由清单固定。

输入 JSON 采用[集成清单](README.integrations.md)的字段，差异如下。

- `commit`、`tree`、`branch` 为本次经典仓完整 HEAD、树及具名分支。上游生产提交由 `baseSha256` 单独绑定基础批的 `frozen.json`，可与本次提交不同。仅需清单中原相对路径的 Du.Abp 主包。
- `tools` 覆盖原有六个工具和 `nupkg/pack_test_support.py`。两件自有包共用独立的 `0.2.0-preview.unified.YYYYMMDD.N` 版本。普通 `pack` 保持原包名。
- `projects` 只含表列两项。取对应普通 Release 工程和实包的 `assembly`、`rootNamespace`、`external` 和已核对的第三方还原图 `assets`。两项 `dependencies` 都只列 `Du.Abp`，以方括号精确限定基础版本。平面离线源仅包含 `archives` 所列的第三方包，使用小写文件名。

```sh
python3 -B nupkg/pack_test_support.py --input "$plan" --input-sha256 "$approved_sha" \
  --base "$base_manifest" --mirror "$mirror" --output "$out"
python3 -B -m unittest discover -s nupkg/tests -p 'test_pack*.py' -v
```

输出目录必须尚不存在。核对进程退出码和 `base/manifest.json`，按 `base/commands.jsonl`、`base/staging` 和 `base/export.json` 追溯实物及来源。逐件复核 `feed`、`symbols` 归档及发布前标记。Du.Abp 副本在输出根目录。用同提交普通 Release 包作参照，比较 API 清单及资源并执行严格 ApiCompat。失败时保留首个错误和本批目录，变更候选时换号重验。

## 独立消费

将 [测试工程](../test/Unified.TestSupport.PackageConsumer) 的两个源文件独立复制到仓外空目录，在其父目录保留同一 SDK 锁。创建专用 NuGet 配置，清空继承源和后备目录。将两个新增 ID 及 Du.Abp 精确映射到只含三件实物的源，第三方只取上述离线源。分别设置本轮独立的缓存、用户和临时目录，在消费者目录执行。

```sh
dotnet restore --configfile "$config" -p:DuTestSupportVersion="$version" --disable-build-servers
dotnet build -c Release --no-restore -p:DuTestSupportVersion="$version" --disable-build-servers
dotnet exec bin/Release/net10.0/Unified.TestSupport.PackageConsumer.dll
```

核对直接和传递依赖、还原图、缓存元数据、包内 DLL、Release 输出与程序打印的四个装载摘要。缺包、同号换件、框架回流、程序集重复或来源不符都应停止交接。程序在同一测试会话中分别直接激活作业和通过作用域解析作业，检查两种路径的释放次数。未连接实际队列。回退时将消费入口、测试包、基础包及配置一同恢复到原锁，用独立缓存重验。
