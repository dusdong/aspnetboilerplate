# .NET 10 新主版本候选制包

这个入口从同一干净的框架提交生产 `11.0.0-preview.1`。需要 Python 3.11 或以上、仓库 `global.json` 锁定的 .NET SDK，以及协调仓 OpenSpec 中同一批的 `candidate-mapping.json` 与同目录的 `core-baseline.json`。为输出选择开发卷上的绝对路径。验证副本的 `origin` 应为维护 fork，指定本地候选分支和完整提交。

在候选检出根目录执行。先生产五核心，供单目标消费者启动。第二步继续使用同一个输出目录，用五份已核对的核心实包按顺序制取六个配套模块。

```sh
python3 -B nupkg/pack-next-major.py core \
  --commit "$candidate_commit" --branch refs/heads/codex/net10-next11 \
  --mapping "$candidate_mapping" --output "$candidate_output"

python3 -B nupkg/pack-next-major.py modules \
  --commit "$candidate_commit" --branch refs/heads/codex/net10-next11 \
  --mapping "$candidate_mapping" --output "$candidate_output"
```

五核心结束后，`feed/` 含主包，`symbols/` 含符号包，`core-nupkg.sha256` 可从 `feed/` 运行 `shasum -a 256 -c`。完成配套模块后，`nupkg.sha256` 覆盖全部十一件。`core/` 和 `modules/` 记录各自还原、构建、制包、资源、包成员、PDB 和源文件核对结果。重新尝试时使用新的输出目录。

制包通过显式 MSBuild 属性和后置导入将源码项目引用换为精确候选包。每包先用独立缓存还原并核对包源、精确版本、包字节和编译及运行资产，然后使用该还原结果构建。除十一件框架候选外，独立引擎、Collection 和第三方包从 nuget.org 还原。普通构建仍按原项目与程序集身份运行。

## 映射消费验证

完整十一包核对后，从协调仓取固定模板 Git 对象与现有 `validation/automapper` 程序，使用新缓存对实包执行映射验收。该消费者从同一候选源还原适配器及 Module Zero 配套包，从 nuget.org 还原锁定的独立引擎、Collection 和 SQLite Provider。结果保存在 `mapping/business.json`、`mapping/consumed.json` 及本次命令日志。

```sh
python3 -B nupkg/pack-next-major.py mapping \
  --commit "$candidate_commit" --branch refs/heads/codex/net10-next11 \
  --mapping "$candidate_mapping" --output "$candidate_output" \
  --consumer-repo "$coordinator"
```
