using Abp.Domain.Entities;

namespace Abp.SqlSugar.Filters.Action;

/// <summary>
/// SqlSugar 操作过滤器执行器接口
/// </summary>
public interface ISqlSugarActionFilterExecuter
{
    /// <summary>
    /// 执行创建审计过滤器
    /// </summary>
    /// <typeparam name="TEntity">实体类型</typeparam>
    /// <typeparam name="TPrimaryKey">主键类型</typeparam>
    /// <param name="entity">实体</param>
    void ExecuteCreationAuditFilter<TEntity, TPrimaryKey>(TEntity entity) where TEntity : class, IEntity<TPrimaryKey>;

    /// <summary>
    /// 执行修改审计过滤器
    /// </summary>
    /// <typeparam name="TEntity">实体类型</typeparam>
    /// <typeparam name="TPrimaryKey">主键类型</typeparam>
    /// <param name="entity">实体</param>
    void ExecuteModificationAuditFilter<TEntity, TPrimaryKey>(TEntity entity) where TEntity : class, IEntity<TPrimaryKey>;

    /// <summary>
    /// 执行删除审计过滤器
    /// </summary>
    /// <typeparam name="TEntity">实体类型</typeparam>
    /// <typeparam name="TPrimaryKey">主键类型</typeparam>
    /// <param name="entity">实体</param>
    void ExecuteDeletionAuditFilter<TEntity, TPrimaryKey>(TEntity entity) where TEntity : class, IEntity<TPrimaryKey>;
}
