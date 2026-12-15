using System;

namespace Abp.Configuration;

/// <summary>
/// 2、定义一个特性用于设置的默认值/范围
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public class AutoSettingDefinitionAttribute : Attribute
{
    public object DefaultValue { get; private set; }

    public SettingScopes Scopes { get; private set; }

    public bool IsVisibleToClients { get; private set; }

    public AutoSettingDefinitionAttribute(object defaultValue, SettingScopes scopes = SettingScopes.Application, bool isVisibleToClients = true)
    {
        this.DefaultValue = defaultValue;
        this.Scopes = scopes;
        this.IsVisibleToClients = isVisibleToClients;
    }
}