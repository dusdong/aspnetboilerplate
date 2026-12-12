using Abp.Configuration.Startup;

namespace Abp.SqlSugar.Configuration
{
    /// <summary>
    /// Abp SqlSugar 配置扩展方法
    /// </summary>
    public static class AbpSqlSugarConfigurationExtensions
    {
        /// <summary>
        /// 获取 Abp SqlSugar 配置
        /// </summary>
        /// <param name="configurations">模块配置</param>
        /// <returns>SqlSugar 配置</returns>
        public static IAbpSqlSugarConfiguration AbpSqlSugar(this IModuleConfigurations configurations)
        {
            return configurations.AbpConfiguration.Get<IAbpSqlSugarConfiguration>();
        }
    }
}
