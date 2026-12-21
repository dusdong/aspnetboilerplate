# 10.6 统一映射适配器

经典框架只从 [Abp.AutoMapper.csproj](../src/Abp.AutoMapper/Abp.AutoMapper.csproj) 生成 `Abp.AutoMapper.dll`。NuGet 包名为 `Du.Abp.AutoMapper`，根命名空间为 `Abp`。两代引擎共用同一工程。默认预验只限本地研发，禁止分发。

- 默认源码构建使用 AutoMapper 14 和 Collection 11。直接执行 `dotnet pack` 不出包。
- 新的本地候选使用 `DuUnified=true` 和 `DuUnifiedMapperLine=Mit14`。引擎复用签后 Du.AutoMapper 14.0.2。集合要求同日 `11.0.2-preview.local.YYYYMMDD.N`，N 是集合自身的正整数序号。两件使用 net8.0 资产，框架和适配器使用 net10.0。
- 保留原研究入口。省略 `DuUnifiedMapperLine` 且启用统一构建时，仅接受原 16.2.0 与 13.0.0 同日 unified 版本。只限原有本地研究与复验，禁止外发衍生源码、补丁和产物。
- 从旧映射组合迁移时，按[调用方变更](../doc/du/framework-changes.md#automapper-适配器)同步切换扩展和引擎。仅在[复验历史五包](zero-extensions.md#重建)时使用原提交。

## 公司内部生产候选

[基础批用途约定](README.base.md#公司内部生产候选)同样适用。Mit14 新批计划另设 `"purpose": "internal-production"`，给制备命令增加 `--purpose internal-production`，源码调试不传。基础与映射清单的 `source.purpose` 及集合包的 `source.purpose` 均须一致。原签后引擎维持原身份、许可和摘要。核对适配器交接清单的顶层 `purpose` 及主、符号包声明。旧预验入口保持两处用途均缺省。

## 源码调试

从已核准批次取框架、引擎和集合三个版本。独立工作目录使用 SDK 10.0.405、隔离 HOME 和缓存，NuGet.Config 清除继承源、禁止后备文件夹，受控包只映射到本批源。以下命令在经典仓的独立副本执行。

```sh
dotnet build src/Abp.AutoMapper/Abp.AutoMapper.csproj -c Release --configfile "$config" \
  -p:DuUnified=true -p:DuUnifiedMapperLine=Mit14 -p:DuUnifiedFrameworkVersion="$framework" \
  -p:DuUnifiedEngineVersion="$engine" -p:DuUnifiedCollectionVersion="$collection"
```

开发时使用同树 Abp 工程和精确 Du 映射包。Mit14 沿用单参数 MapperConfiguration 构造，只有原 16.2.0 入口定义 `ABP_UNIFIED_AUTOMAPPER` 并传入 NullLoggerFactory。直接引用 AutoMapper 16 的调用方须单独迁移。仅替换程序集可能因找不到 AutoMapper 16.0.0.0 而失败。

## 独立制包

沿用[基础批](README.base.md)的生产提交、树、分支与版本。同批适配器 ID 必须尚未占用。交接前按独立渠道取得的摘要核对两份上游清单和命令入口。先在隔离副本用上面的命令加 `-p:DuUnifiedPack=true` 核准实际制包还原图。输入清单使用以下 JSON 字段，须在制包前独立核准。

- `commit`、`tree`、`branch`、`version` 与基础批一致。`baseSha256` 和 `engineSha256` 分别固定十包清单与引擎、集合清单。
- `tools` 按仓内相对路径列出基础入口的四个工具，以及 `nupkg/pack_integrations.py` 和 `nupkg/pack_adapter.py` 的 SHA-256。
- 新线指定 `"mapperLine": "Mit14"`，在经典仓根通过 `sys.path.insert(0, "nupkg")` 导入 `pack_adapter`，用 `plan.update(pack_adapter.worktree_inputs(plan["commit"]))` 写入 `files`、`tools` 和 `changes`。涵盖公共输入、适配器目录、未忽略的新增项、删除项与工具变化。保留对应字节。Git 提交只标识修改起点。
- 基础清单用 `dll.path` 表示包内路径。新映射清单用 `dll.member` 指定包内路径，`dll.path` 为独立文件。逐件核对 SDK，复用引擎为 10.0.404，新制集合和框架为 10.0.405。引擎须来自签后归档，禁止重制。原研究路线省略 `mapperLine`，沿用原清单和历史工具。
- `archives` 按外部 `ID/版本` 记录制包资产图中的原始 nupkg 摘要。离线目录仅放这些归档，文件名全小写。三条受控边从上游清单读取。

在具名分支的经典仓根执行，路径均为无链接绝对路径，输出目录须未占用。工具只在导出副本中移除旧 14/11 注入，核对显式制包的三条依赖与实际归档。源码随 PDB 嵌入，Mit14 工作树的 Source Link 映射必须为空。

```sh
python3 -B nupkg/pack_adapter.py --input "$plan" --input-sha256 "$digest" \
  --base "$base_manifest" --engine "$engine_manifest" --mirror "$mirror" --output "$out"
python3 -B -m unittest discover -s nupkg/tests -p 'test_pack_adapter.py'
```

检查 `base/commands.jsonl`、`base/export.json`、`base/manifest.json` 和 `feed`、`symbols`。独立消费前将三件上游包和适配器复制到专用源并复核摘要。按[扩展验收](README.unified-extensions.md)执行实包测试。另用发行仓 `validation/automapper-minimal` 只直接引用适配器，核对 4 件实载。用 `--duplicate-context` 确认重复加载失败。用 `validation/automapper` 核对固定模板与关系型投影。发布和旧版整批恢复分别验证。

## 新批的独立复核

使用发行仓 `eng/verify_unified_consumer.py preflight` 检查新制号。计划的 `versions` 仅列待制件，`inputs` 合并本步 `files` 与 `tools`。增加 `"mapperLine": "Mit14"` 和 `"reused": {"Du.AutoMapper": {"version": "14.0.2", "sha256": "1eed2eb884ebbb4885874ff48511b86b5e729c1be17257c2dfcb87e90d63a180"}}`，指定的本地源须包含该签后原件。逐一核对本地历史登记、主包和符号包。已占用须换号并联动依赖方。

`role` 子命令接收另行核准摘要的组合索引。顶层 `mapperLine` 为 `Mit14`，`packages` 下逐件保留版本、依赖、主包、符号包与来源，统一将 `dll.path` 和 `pdb.path` 写为包内路径。先以适配器为唯一根，再验完整十三件。另查跨加载上下文的实载报告。历史验收按原工具和原批次执行。
