using Abp.Dependency;
using Abp.Domain.Repositories;
using Abp.Runtime.Caching;

namespace Abp.Application.Features;

public static class FeatureCheckerExtension
{
    /// <summary>
    /// 替换 IFeatureChecker 的原有 IsEnabled()
    /// 原有的 IsEnabled() 总是查找
    /// </summary>
    /// <param name="featureChecker"></param>
    /// <param name="featureName"></param>
    /// <returns></returns>
    public static bool IsEnabledNew(this IFeatureChecker featureChecker, string featureName)
    {
        var cacheManager = IocManager.Instance.Resolve<ICacheManager>();

        return cacheManager.FeatureIsEnable().Get(featureName, () =>
        {
            var featureRepository = IocManager.Instance.Resolve<IRepository<EditionFeatureSetting, long>>();

            var feature = featureRepository.FirstOrDefault(x => x.Name == featureName);

            return feature?.Value != null && feature.Value.ToLower() == "true";
        });
    }

    #region Cache

    public static ITypedCache<string, bool> FeatureIsEnable(this ICacheManager cacheManager)
    {
        return cacheManager.GetTenantCache<string, bool>(AbpExtensionConsts.CacheName + ".FeatureIsEnable");
    }

    #endregion
}