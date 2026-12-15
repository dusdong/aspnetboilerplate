# Zero 扩展的构建与历史复验

当前 10.6 只从经典仓的 [Abp.AutoMapper](README.adapter.md) 构建 `Du.Abp.AutoMapper`。随后按[四扩展构建与复验](README.unified-extensions.md)构建 Extension、Web.Extension、SqlSugar 和 Infrastructure。源码调试与包消费均使用这一适配器。

[CommonHelper](../src/Abp.Extension/Helpers/CommonHelper.cs) 保留原文件的来源说明。验证 `ISettingsHelper` 和 [SettingService](../src/Abp.Infrastructure/Infrastructure/Settings/SettingService.cs) 时，须覆盖列表和枚举转换，以及在不同区域设置下写入再读回同一个值。

## 重建

旧五包和十五包的制备入口已从当前工作树移除。下列命令仅用于历史复验。使用该批次的独立检出，按原记录核对完整提交、工具摘要、源码、依赖、SDK 与已批准的叠加文件。保留原始回执和归档，不得用当前工具、同名程序集或新生成的摘要替换原件。

| 组合 | 在原检出中使用的入口 | 核对内容 |
| --- | --- | --- |
| 历史五包 | `nupkg/pack-zero-extensions.py` | 例如 `0.2.0-preview.aspire1` 的经典仓提交为 `798463786e1b592284bd98a1bf4c9db0caa3294b`。按原锁使用扩展、映射适配器和测试 |
| 10.6 隔离试用 | `nupkg/pack-zero-trial.py` | 经典源码为 `d557e85701b4570b96ac25cd262fb4a79ea5beb9`。脚本另按原工具清单取件。镜像包含原十个签后框架包和允许的第三方包 |
| 本地服务补丁 | 同一试用脚本的 `--servicing-input` 模式 | 按[补丁说明](README.next-major.md#隔离的本地服务补丁)取原分支、基线、工具叠加及全部摘要。第三方镜像不能含框架或扩展包 |

在对应历史检出根目录执行。将 `classic_commit` 设为该批次要求的检出提交，`run` 设为未使用的绝对路径，`version` 设为重建专用的新批号。先确认原脚本与依赖的摘要。`private_clone` 仅供原工具提取历史扩展和测试。无法取得完整输入时停止重建。

```sh
set -eu
test "$(git rev-parse HEAD)" = "$classic_commit"
umask 077
mkdir "$run"
mkdir "$run/tmp" "$run/home"
export TMPDIR="$run/tmp" HOME="$run/home" DOTNET_CLI_HOME="$run/home"
export NUGET_PACKAGES="$run/packages" NUGET_HTTP_CACHE_PATH="$run/http"
```

按批次只选择下列一种命令。历史五包使用原脚本的 `--test` 验证扩展消费者、设置转换、映射与 Hangfire。

```sh
python3 -B nupkg/pack-zero-extensions.py --abpcore "$private_clone" \
  --artifacts "$run/framework" --output "$run/feed" --version "$version" --test
```

隔离试用的重建版本采用 `0.2.0-preview.z106.N`，使用原批次源映射。原工具可能访问公开包源。

```sh
python3 -B nupkg/pack-zero-trial.py --abpcore "$private_clone" --source "$mirror" \
  --artifacts "$run/trial" --version "$version"
```

本地服务补丁采用 `0.2.0-preview.svc.YYYYMMDD.N`，同时提供已核准的输入和独立保存的摘要。

```sh
python3 -B nupkg/pack-zero-trial.py --abpcore "$private_clone" --source "$third_party_mirror" \
  --artifacts "$run/servicing" --version "$version" \
  --servicing-input "$approved_input" --input-sha256 "$approved_sha256"
```

十五包按八个集成、五个扩展和两个观测件核对。分别检查还原图、包源、精确依赖、归档和 DLL 摘要、测试结果与实际加载。核对 `inputs.json`、`inputs.diff` 和 `receipt.json`，服务补丁还需核对各角色的 `stages` 与 `commands.jsonl`。所有输出只留在独立的本地目录。

## 离线核对十五包

当前检出仅提供归档校验。将 `feed` 指向历史十五包平面目录，`receipt` 指向原始回执，`receipt_sha256` 使用独立保存的原始回执摘要。目录和文件使用无链接的绝对路径。此命令不重建包，也不能代替原始消费者测试。

```sh
python3 -B nupkg/zero_servicing.py "$feed" "$receipt" "$receipt_sha256"
```
