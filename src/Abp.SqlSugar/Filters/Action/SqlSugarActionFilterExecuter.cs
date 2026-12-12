using Abp.Dependency;
using Abp.Domain.Entities;

namespace Abp.SqlSugar.Filters.Action;

/// <summary>
/// SqlSugar 操作过滤器执行器
/// </summary>
public class SqlSugarActionFilterExecuter : ISqlSugarActionFilterExecuter, ITransientDependency
{
    private readonly IEnumerable<ISqlSugarActionFilter> _filters;
    private readonly Dictionary<SqlSugarActionFilterType, List<ISqlSugarActionFilter>> _filtersByType;

    /// <summary>
    /// 构造函数
    /// </summary>
    /// <param name="filters">操作过滤器集合</param>
    public SqlSugarActionFilterExecuter(IEnumerable<ISqlSugarActionFilter> filters)
    {
        _filters = filters ?? Enumerable.Empty<ISqlSugarActionFilter>();
        _filtersByType = _filters
            .GroupBy(f => f.FilterType)
            .ToDictionary(g => g.Key, g => g.ToList());
    }

    /// <inheritdoc/>
    public void ExecuteCreationAuditFilter<TEntity, TPrimaryKey>(TEntity entity) where TEntity : class, IEntity<TPrimaryKey>
    {
        ExecuteFiltersByType<TEntity, TPrimaryKey>(entity, SqlSugarActionFilterType.Creation);
    }

    /// <inheritdoc/>
    public void ExecuteModificationAuditFilter<TEntity, TPrimaryKey>(TEntity entity) where TEntity : class, IEntity<TPrimaryKey>
    {
        ExecuteFiltersByType<TEntity, TPrimaryKey>(entity, SqlSugarActionFilterType.Modification);
    }

    /// <inheritdoc/>
    public void ExecuteDeletionAuditFilter<TEntity, TPrimaryKey>(TEntity entity) where TEntity : class, IEntity<TPrimaryKey>
    {
        ExecuteFiltersByType<TEntity, TPrimaryKey>(entity, SqlSugarActionFilterType.Deletion);
    }

    private void ExecuteFiltersByType<TEntity, TPrimaryKey>(TEntity entity, SqlSugarActionFilterType filterType)
        where TEntity : class, IEntity<TPrimaryKey>
    {
        if (_filtersByType.TryGetValue(filterType, out var filters))
        {
            foreach (var filter in filters)
            {
                filter.ExecuteFilter<TEntity, TPrimaryKey>(entity);
            }
        }
    }
}
