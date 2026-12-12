using Abp.Dependency;
using SqlSugar;

namespace Abp.SqlSugar.Filters.Query;

/// <summary>
/// SqlSugar 查询过滤器执行器
/// </summary>
public class SqlSugarQueryFilterExecuter : ISqlSugarQueryFilterExecuter, ITransientDependency
{
    private readonly IEnumerable<ISqlSugarQueryFilter> _filters;

    /// <summary>
    /// 构造函数
    /// </summary>
    /// <param name="filters">过滤器集合</param>
    public SqlSugarQueryFilterExecuter(IEnumerable<ISqlSugarQueryFilter> filters)
    {
        _filters = filters;
    }

    /// <inheritdoc/>
    public void ExecuteFilters<TEntity>(ISqlSugarClient client) where TEntity : class
    {
        foreach (var filter in _filters)
        {
            if (filter.IsEnabled)
            {
                filter.ExecuteFilter<TEntity>(client);
            }
        }
    }
}
