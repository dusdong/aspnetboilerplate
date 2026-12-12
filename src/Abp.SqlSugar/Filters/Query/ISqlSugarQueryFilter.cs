using Abp.Dependency;
using SqlSugar;

namespace Abp.SqlSugar.Filters.Query;

/// <summary>
/// SqlSugar 查询过滤器接口
/// </summary>
public interface ISqlSugarQueryFilter : ISingletonDependency
{
    /// <summary>
    /// 过滤器名称
    /// </summary>
    string FilterName { get; }

    /// <summary>
    /// 是否启用
    /// </summary>
    bool IsEnabled { get; }

    /// <summary>
    /// 执行过滤器
    /// </summary>
    /// <typeparam name="TEntity">实体类型</typeparam>
    /// <param name="client">SqlSugar 客户端</param>
    void ExecuteFilter<TEntity>(ISqlSugarClient client) where TEntity : class;
}
