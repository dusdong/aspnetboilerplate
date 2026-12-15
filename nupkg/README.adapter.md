# 10.6 统一映射适配器

经典框架只从 [Abp.AutoMapper.csproj](../src/Abp.AutoMapper/Abp.AutoMapper.csproj) 生成 `Abp.AutoMapper.dll`。NuGet 包名为 `Du.Abp.AutoMapper`，根命名空间为 `Abp`。两代引擎共用同一工程。本批只限本地研发，禁止分发。

- 默认源码构建使用 AutoMapper 14 和 Collection 11。直接执行 `dotnet pack` 不出包。
- 统一构建使用 Du.AutoMapper 16 和 Du.AutoMapper.Collection 13。制包使用下方的专用入口，由框架制包规则添加 `Du.` 前缀。
- 从旧映射组合迁移时，按[调用方变更](../doc/du/framework-changes.md#automapper-适配器)同步切换扩展和引擎。仅在[复验历史五包](zero-extensions.md#重建)时使用原提交。

## 源码调试

从已核准批次取框架、引擎和集合三个版本。独立工作目录使用 SDK 10.0.405、隔离 HOME 和缓存，NuGet.Config 清除继承源、禁止后备文件夹，受控包只映射到本批源。以下命令在经典仓的独立副本执行。

```sh
dotnet build src/Abp.AutoMapper/Abp.AutoMapper.csproj -c Release --configfile "$config" \
  -p:DuUnified=true -p:DuUnifiedFrameworkVersion="$framework" \
  -p:DuUnifiedEngineVersion="$engine" -p:DuUnifiedCollectionVersion="$collection"
```

开发时使用 Abp 工程和精确 Du 映射包。引擎 16.2.0 需要带日志工厂的构造，模块使用 NullLoggerFactory。直接在应用里构造旧版 MapperConfiguration 的调用须另查。

## 独立制包

沿用[基础批](README.base.md)的生产提交、树、分支与版本。同批适配器 ID 必须尚未占用。交接前按独立渠道取得的摘要核对两份上游清单和命令入口。先在隔离副本用上面的命令加 `-p:DuUnifiedPack=true` 核准实际制包还原图。输入清单使用以下 JSON 字段，须在制包前独立核准。

- `commit`、`tree`、`branch`、`version` 与基础批一致。`baseSha256` 和 `engineSha256` 分别固定十包清单与引擎、集合清单。
- `tools` 按仓内相对路径列出基础入口的四个工具，以及 `nupkg/pack_integrations.py` 和 `nupkg/pack_adapter.py` 的 SHA-256。
- `files` 逐件记录 `pack_base.INPUTS` 和 `git ls-files -- src/Abp.AutoMapper` 所列工作树文件的 SHA-256。保留对应字节。Git 提交只标识修改起点。
- `archives` 按外部 `ID/版本` 记录制包资产图中的原始 nupkg 摘要。离线目录仅放这些归档，文件名全小写。三条受控边从上游清单读取。

在具名分支的经典仓根执行，路径均为无链接绝对路径，输出目录须未占用。工具只在导出副本中移除旧 14/11 注入，核对显式制包的三条依赖与实际归档。源码随 PDB 嵌入。

```sh
python3 -B nupkg/pack_adapter.py --input "$plan" --input-sha256 "$digest" \
  --base "$base_manifest" --engine "$engine_manifest" --mirror "$mirror" --output "$out"
python3 -B -m unittest discover -s nupkg/tests -p 'test_pack_adapter.py'
```

检查 `base/commands.jsonl`、`base/export.json`、`base/manifest.json` 和 `feed`、`symbols`。独立消费前将三件上游包和适配器复制到专用源并复核摘要。按[扩展验收](README.unified-extensions.md)执行实包测试。另用发行仓 `validation/automapper-minimal` 只直接引用适配器，核对 4 件实载。用 `--duplicate-context` 确认重复加载失败。用 `validation/automapper` 核对固定模板与关系型投影。发布和旧版整批恢复分别验证。
