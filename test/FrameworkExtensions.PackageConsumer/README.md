# 扩展候选包消费验证

## 10.6 统一构建

从独立目录按[四项扩展的实包验证](../../nupkg/README.unified-extensions.md#用实际包复验)运行。还原与构建都要显式传入同一批的 `-p:ExtensionVersion` 和仅包含已核输入的源配置。项目默认版本指向历史批次。

## 10.5 历史组合

此入口只声明两个顶层 PackageReference。通过四包传递图测试 SQL 事务内写读、回滚和超时，读取 Infrastructure 嵌入的 XML，并验证 Web 异常过滤器及日期绑定。它不连接外部数据库。

先准备只含所验批次的本地目录。原栈和 Du 使用不同目录与缓存。以下命令在独立目录运行，`source_dir` 为当前项目目录的绝对路径，`candidate_dir` 为该批次包目录。将项目文件和入口复制到空的消费目录，可以排除生成器或父仓项目引用带入源码。

```sh
mkdir consumer
cp "$source_dir"/FrameworkExtensions.PackageConsumer.csproj "$source_dir"/Program.cs consumer/
cd consumer
dotnet restore --packages "$PWD/packages" --source "$candidate_dir" --source https://api.nuget.org/v3/index.json -p:ExtensionVersion=0.1.0-preview.2
dotnet run --no-restore -c Release -p:ExtensionVersion=0.1.0-preview.2
```

原栈使用 `0.1.0-preview.1` 及 ABP 10.4.0，Du 线使用 `0.1.0-preview.2` 及 Du 10.5.4 基础组合。正式核对来源时为四个 `Du.Abp.{Extension,Web.Extension,SqlSugar,Infrastructure}` 配置指向本次源的精确映射，并检查空缓存中每包的 `.nupkg.metadata`。将输出目录中的 DLL 与 nupkg 的 `lib/net10.0/` 文件逐字节比对。此处验证只覆盖上述组件消费路径，完整宿主需要另验 SQL Server、EF 映射和启动装配。
