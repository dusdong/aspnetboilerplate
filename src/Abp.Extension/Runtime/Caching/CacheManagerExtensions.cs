using Abp.Dependency;
using Abp.Domain.Uow;
using Abp.Runtime.Session;

namespace Abp.Runtime.Caching;

public static class CacheManagerExtensions
{
    public static ITypedCache<TKey, TValue> GetTenantCache<TKey, TValue>(this ICacheManager cacheManager, string name)
    {
        return GetCacheByTenantId<TKey, TValue>(cacheManager, name, GetCurrentTenantIdOrNull());
    }

    public static ITypedCache<TKey, TValue> GetCacheByTenantId<TKey, TValue>(this ICacheManager cacheManager, string name, int? tenantId)
    {
        return cacheManager.GetCache(name + "@" + tenantId).AsTyped<TKey, TValue>();
    }

    /// <summary>
    /// 取得当前租户Id，参考 DapperActionFilterBase
    /// 注意：后台任务无法取得 TenantId
    /// </summary>
    /// <returns></returns>
    public static int? GetCurrentTenantIdOrNull()
    {
        var currentUow = IocManager.Instance.Resolve<ICurrentUnitOfWorkProvider>();

        if (currentUow?.Current != null)
        {
            return currentUow.Current.GetTenantId();
        }

        return IocManager.Instance.Resolve<IAbpSession>().TenantId;
    }
}