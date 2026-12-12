using Abp.Configuration.Startup;
using Abp.Dependency;
using Abp.Domain.Entities;
using Abp.Domain.Uow;
using Abp.SqlSugar.Configuration;
using SqlSugar;

namespace Abp.SqlSugar.Filters.Query;

/// <summary>
/// 可选租户查询过滤器
/// </summary>
public class MayHaveTenantSqlSugarQueryFilter : ISqlSugarQueryFilter, ITransientDependency
{
    private readonly ICurrentUnitOfWorkProvider _currentUnitOfWorkProvider;
    private readonly IAbpSqlSugarConfiguration _configuration;
    private readonly IMultiTenancyConfig _multiTenancyConfig;

    /// <summary>
    /// 构造函数
    /// </summary>
    /// <param name="currentUnitOfWorkProvider">当前工作单元提供者</param>
    /// <param name="configuration">SqlSugar 配置</param>
    /// <param name="multiTenancyConfig">多租户配置</param>
    public MayHaveTenantSqlSugarQueryFilter(
        ICurrentUnitOfWorkProvider currentUnitOfWorkProvider,
        IAbpSqlSugarConfiguration configuration,
        IMultiTenancyConfig multiTenancyConfig)
    {
        _currentUnitOfWorkProvider = currentUnitOfWorkProvider;
        _configuration = configuration;
        _multiTenancyConfig = multiTenancyConfig;
    }

    /// <inheritdoc/>
    public string FilterName => AbpDataFilters.MayHaveTenant;

    /// <inheritdoc/>
    public bool IsEnabled =>
        _multiTenancyConfig.IsEnabled &&
        _configuration.EnableMultiTenantFilter &&
        _currentUnitOfWorkProvider.Current?.IsFilterEnabled(FilterName) == true;

    /// <inheritdoc/>
    public void ExecuteFilter<TEntity>(ISqlSugarClient client) where TEntity : class
    {
        if (typeof(IMayHaveTenant).IsAssignableFrom(typeof(TEntity)))
        {
            var tenantId = _currentUnitOfWorkProvider.Current?.GetTenantId();
            client.QueryFilter.AddTableFilter<IMayHaveTenant>(it => it.TenantId == tenantId);
        }
    }
}
