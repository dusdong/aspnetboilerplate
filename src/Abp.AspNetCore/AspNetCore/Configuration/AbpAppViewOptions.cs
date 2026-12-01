using System.Collections.Generic;

namespace Abp.AspNetCore.Configuration;

/// <summary>
/// 控制旧 AngularJS 集成的应用视图加载。
/// </summary>
public class AbpAppViewOptions
{
    /// <summary>
    /// 是否允许客户端加载本地 Razor 视图。默认关闭。
    /// </summary>
    public bool IsAppViewLoadingEnabled { get; set; }

    /// <summary>
    /// 按目录边界区分大小写匹配的允许前缀。空列表不附加目录限制，
    /// 含有条目但所有条目均为空白的列表不允许任何目录。
    /// </summary>
    public List<string> AppViewAllowedPathPrefixes { get; } = new();
}
