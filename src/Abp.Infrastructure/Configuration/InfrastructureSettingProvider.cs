using System.Collections.Generic;
using Abp.Localization;

namespace Abp.Configuration
{
    public class InfrastructureSettingProvider : SettingProvider
    {
        public override IEnumerable<SettingDefinition> GetSettingDefinitions(SettingDefinitionProviderContext context)
        {
            return new List<SettingDefinition>
                   {
                       new SettingDefinition(
                           InfrastructureSettingName.User.ThemeColor,
                           "white",
                           new FixedLocalizableString("主题颜色"),
                           scopes: SettingScopes.User,
                           isVisibleToClients: true
                           ),

                       new SettingDefinition(
                           InfrastructureSettingName.User.FontSize,
                           "normal",
                           new FixedLocalizableString("字体大小"),
                           scopes: SettingScopes.User,
                           isVisibleToClients: true
                           ),

                       new SettingDefinition(
                           InfrastructureSettingName.User.PageSize,
                           "20",
                           new FixedLocalizableString("每页行数"),
                           scopes: SettingScopes.User,
                           isVisibleToClients: true
                           ),

                       new SettingDefinition(
                           InfrastructureSettingName.User.DateRange,
                           "month",
                           new FixedLocalizableString("日期范围"),
                           scopes: SettingScopes.User,
                           isVisibleToClients: true
                           )
                   };
        }
    }
}
