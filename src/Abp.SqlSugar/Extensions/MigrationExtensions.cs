using System.Text.RegularExpressions;

namespace Abp.SqlSugar.Extensions;

/// <summary>
/// 迁移辅助扩展（阶段 F）
/// 主要用于从 Abp.Dapper 迁移到 Abp.SqlSugar 时的常见兼容处理。
/// </summary>
public static class MigrationExtensions
{
    private static readonly Regex OrderByPrefixRegex =
        new Regex(@"^\s*order\s+by\s+", RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    /// <summary>
    /// 规范化 OrderBy 字符串，去除可能存在的 "Order by" 前缀。
    /// 当 orderBy 为空时使用 defaultOrderBy，并同样做前缀清洗。
    /// </summary>
    public static string NormalizeOrderBy(this string? orderBy, string defaultOrderBy)
    {
        var value = string.IsNullOrWhiteSpace(orderBy) ? defaultOrderBy : orderBy;
        if (string.IsNullOrWhiteSpace(value))
        {
            return defaultOrderBy;
        }

        return OrderByPrefixRegex.Replace(value, string.Empty).Trim();
    }

}
