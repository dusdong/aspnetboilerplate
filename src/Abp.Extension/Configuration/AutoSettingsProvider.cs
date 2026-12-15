using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Abp.Reflection;

namespace Abp.Configuration;

/// <summary>
///3、把所有继承至ISettings的设置类都注册到SettingProvider中，这里我直接使用的反射，从属性特性上读取设置的配置
/// </summary>
public class AutoSettingsProvider : SettingProvider
{
    private readonly IAssemblyFinder _assemblyFinder;

    public AutoSettingsProvider(IAssemblyFinder assemblyFinder)
    {
        _assemblyFinder = assemblyFinder;
    }

    public override IEnumerable<SettingDefinition> GetSettingDefinitions(SettingDefinitionProviderContext context)
    {
        var settings = new List<SettingDefinition>();

        foreach (var assembly in _assemblyFinder.GetAllAssemblies())
        {
            var types = assembly
                .GetTypes()
                .Where(t => t.IsClass && typeof(ISettings).IsAssignableFrom(t));
            foreach (var type in types)
            {
                var scopes = SettingScopes.All;
                foreach (var p in type.GetProperties())
                {
                    var key = AutoSettingsUtils.CreateSettingName(type, p.Name);
                    var isVisibleToClients = false;
                    var defaultValue = AutoSettingsUtils.GetDefaultValue(p.PropertyType);
                    var attr = p.GetCustomAttribute<AutoSettingDefinitionAttribute>();
                    if (attr != null)
                    {
                        scopes = attr.Scopes;
                        defaultValue = attr.DefaultValue;
                        isVisibleToClients = attr.IsVisibleToClients;
                    }

                    settings.Add(new SettingDefinition(
                        name: key,
                        defaultValue: defaultValue?.ToString(),
                        scopes: scopes,
                        isVisibleToClients: isVisibleToClients
                    ));
                }
            }
        }

        return settings;
    }
}