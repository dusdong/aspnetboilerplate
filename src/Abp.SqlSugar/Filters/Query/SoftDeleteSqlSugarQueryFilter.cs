using Abp.Dependency;
using Abp.Domain.Entities;
using Abp.Domain.Uow;
using Abp.SqlSugar.Configuration;
using SqlSugar;

namespace Abp.SqlSugar.Filters.Query;

/// <summary>
/// 软删除查询过滤器
/// </summary>
public class SoftDeleteSqlSugarQueryFilter : ISqlSugarQueryFilter, ITransientDependency
{
    private readonly ICurrentUnitOfWorkProvider _currentUnitOfWorkProvider;
    private readonly IAbpSqlSugarConfiguration _configuration;

    /// <summary>
    /// 构造函数
    /// </summary>
    /// <param name="currentUnitOfWorkProvider">当前工作单元提供者</param>
    /// <param name="configuration">SqlSugar 配置</param>
    public SoftDeleteSqlSugarQueryFilter(
        ICurrentUnitOfWorkProvider currentUnitOfWorkProvider,
        IAbpSqlSugarConfiguration configuration)
    {
        _currentUnitOfWorkProvider = currentUnitOfWorkProvider;
        _configuration = configuration;
    }

    /// <inheritdoc/>
    public string FilterName => AbpDataFilters.SoftDelete;

    /// <inheritdoc/>
    public bool IsEnabled =>
        _configuration.EnableSoftDeleteFilter &&
        _currentUnitOfWorkProvider.Current?.IsFilterEnabled(FilterName) == true;

    /// <inheritdoc/>
    public void ExecuteFilter<TEntity>(ISqlSugarClient client) where TEntity : class
    {
        if (typeof(ISoftDelete).IsAssignableFrom(typeof(TEntity)))
        {
            client.QueryFilter.AddTableFilter<ISoftDelete>(it => it.IsDeleted == false);
        }
    }
}
