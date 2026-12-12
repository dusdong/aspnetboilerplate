using Abp.Domain.Entities;

namespace Abp.SqlSugar.Filters.Action;

/// <summary>
/// SqlSugar 操作过滤器类型
/// </summary>
public enum SqlSugarActionFilterType
{
    /// <summary>
    /// 创建审计
    /// </summary>
    Creation,

    /// <summary>
    /// 修改审计
    /// </summary>
    Modification,

    /// <summary>
    /// 删除审计
    /// </summary>
    Deletion
}

/// <summary>
/// SqlSugar 操作过滤器接口
/// </summary>
public interface ISqlSugarActionFilter
{
    /// <summary>
    /// 过滤器类型
    /// </summary>
    SqlSugarActionFilterType FilterType { get; }

    /// <summary>
    /// 执行过滤器
    /// </summary>
    /// <typeparam name="TEntity">实体类型</typeparam>
    /// <typeparam name="TPrimaryKey">主键类型</typeparam>
    /// <param name="entity">实体</param>
    void ExecuteFilter<TEntity, TPrimaryKey>(TEntity entity) where TEntity : class, IEntity<TPrimaryKey>;
}
