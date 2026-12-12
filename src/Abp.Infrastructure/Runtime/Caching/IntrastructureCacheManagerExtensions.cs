using System.Collections.Generic;
using Abp.Infrastructure.Settings;

namespace Abp.Runtime.Caching
{
    public static class SystemCacheManagerExtensions
    {
        #region Setting

        public static ITypedCache<string, T> LoadSetting<T>(this ICacheManager cacheManager)
        {
            return cacheManager.GetTenantCache<string, T>(AbpInfrastructureConsts.CacheName + ".LoadSetting");
        }

        public static ITypedCache<int, IList<Setting>> GetAllSettings(this ICacheManager cacheManager)
        {
            return cacheManager.GetTenantCache<int, IList<Setting>>(AbpInfrastructureConsts.CacheName + ".GetAllSettings");
        }

        #endregion
    }
}
