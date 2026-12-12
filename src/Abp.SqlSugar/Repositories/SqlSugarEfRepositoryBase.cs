using Abp.Data;
using Abp.Domain.Entities;
using Abp.Domain.Uow;
using Abp.SqlSugar.Filters.Action;
using Abp.SqlSugar.Filters.Query;

namespace Abp.SqlSugar.Repositories;

/// <summary>
/// 基于 EF 的 SqlSugar 仓储基类
/// </summary>
/// <typeparam name="TDbContext">数据库上下文类型</typeparam>
/// <typeparam name="TEntity">实体类型</typeparam>
/// <typeparam name="TPrimaryKey">主键类型</typeparam>
public class SqlSugarEfRepositoryBase<TDbContext, TEntity, TPrimaryKey> : SqlSugarRepositoryBase<TEntity, TPrimaryKey>
    where TEntity : class, IEntity<TPrimaryKey>, new()
    where TDbContext : class
{
    /// <summary>
    /// 构造函数
    /// </summary>
    /// <param name="activeTransactionProvider">活动事务提供者</param>
    /// <param name="currentUnitOfWorkProvider">当前工作单元提供者</param>
    /// <param name="actionFilterExecuter">操作过滤器执行器</param>
    /// <param name="queryFilterExecuter">查询过滤器执行器</param>
    public SqlSugarEfRepositoryBase(
        IActiveTransactionProvider activeTransactionProvider,
        ICurrentUnitOfWorkProvider currentUnitOfWorkProvider,
        ISqlSugarActionFilterExecuter actionFilterExecuter,
        ISqlSugarQueryFilterExecuter queryFilterExecuter)
        : base(activeTransactionProvider, currentUnitOfWorkProvider, actionFilterExecuter, queryFilterExecuter)
    {
    }

    /// <summary>
    /// 创建活动事务提供者参数
    /// </summary>
    /// <returns>活动事务提供者参数</returns>
    protected override ActiveTransactionProviderArgs CreateActiveTransactionProviderArgs()
    {
        return new ActiveTransactionProviderArgs
        {
            {"ContextType", typeof(TDbContext) },
            {"MultiTenancySide", MultiTenancySide }
        };
    }
}

/// <summary>
/// 基于 EF 的 SqlSugar 仓储基类（主键为 int）
/// </summary>
/// <typeparam name="TDbContext">数据库上下文类型</typeparam>
/// <typeparam name="TEntity">实体类型</typeparam>
public class SqlSugarEfRepositoryBase<TDbContext, TEntity> : SqlSugarEfRepositoryBase<TDbContext, TEntity, int>, ISqlSugarRepository<TEntity>
    where TEntity : class, IEntity<int>, new()
    where TDbContext : class
{
    /// <summary>
    /// 构造函数
    /// </summary>
    /// <param name="activeTransactionProvider">活动事务提供者</param>
    /// <param name="currentUnitOfWorkProvider">当前工作单元提供者</param>
    /// <param name="actionFilterExecuter">操作过滤器执行器</param>
    /// <param name="queryFilterExecuter">查询过滤器执行器</param>
    public SqlSugarEfRepositoryBase(
        IActiveTransactionProvider activeTransactionProvider,
        ICurrentUnitOfWorkProvider currentUnitOfWorkProvider,
        ISqlSugarActionFilterExecuter actionFilterExecuter,
        ISqlSugarQueryFilterExecuter queryFilterExecuter)
        : base(activeTransactionProvider, currentUnitOfWorkProvider, actionFilterExecuter, queryFilterExecuter)
    {
    }
}
