using Abp.Dependency;
using Abp.Domain.Entities;
using Abp.Domain.Uow;
using Abp.SqlSugar.Configuration;
using SqlSugar;

namespace Abp.SqlSugar.Filters.Query;

/// <summary>
/// 必须有租户查询过滤器
/// </summary>
public class MustHaveTenantSqlSugarQueryFilter : ISqlSugarQueryFilter, ITransientDependency
{
    private readonly ICurrentUnitOfWorkProvider _currentUnitOfWorkProvider;
    private readonly IAbpSqlSugarConfiguration _configuration;

    /// <summary>
    /// 构造函数
    /// </summary>
    /// <param name="currentUnitOfWorkProvider">当前工作单元提供者</param>
    /// <param name="configuration">SqlSugar 配置</param>
    public MustHaveTenantSqlSugarQueryFilter(
        ICurrentUnitOfWorkProvider currentUnitOfWorkProvider,
        IAbpSqlSugarConfiguration configuration)
    {
        _currentUnitOfWorkProvider = currentUnitOfWorkProvider;
        _configuration = configuration;
    }

    /// <inheritdoc/>
    public string FilterName => AbpDataFilters.MustHaveTenant;

    /// <inheritdoc/>
    public bool IsEnabled =>
        _configuration.EnableMultiTenantFilter &&
        _currentUnitOfWorkProvider.Current?.IsFilterEnabled(FilterName) == true;

    /// <inheritdoc/>
    public void ExecuteFilter<TEntity>(ISqlSugarClient client) where TEntity : class
    {
        if (typeof(IMustHaveTenant).IsAssignableFrom(typeof(TEntity)))
        {
            var tenantId = _currentUnitOfWorkProvider.Current?.GetTenantId() ?? 0;
            client.QueryFilter.AddTableFilter<IMustHaveTenant>(it => it.TenantId == tenantId);
        }
    }
}
