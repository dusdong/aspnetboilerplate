using System.Collections.Generic;
using Abp.Configuration;

namespace Abp.Helpers;

public class DateTimeSettingProvider : SettingProvider
{
    public const string DefaultStoreTimeZoneId = "DefaultStoreTimeZoneId";

    public override IEnumerable<SettingDefinition> GetSettingDefinitions(SettingDefinitionProviderContext context)
    {
        return new[]
        {
            new SettingDefinition(DefaultStoreTimeZoneId, ""),
        };
    }
}