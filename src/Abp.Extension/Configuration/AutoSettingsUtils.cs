using System;

namespace Abp.Configuration;

public static class AutoSettingsUtils
{
    public static string CreateSettingName(Type type, string propertyName)
    {
        return $"{type.Name}.{propertyName}";
    }

    public static object GetDefaultValue(Type targetType)
    {
        return targetType.IsValueType ? Activator.CreateInstance(targetType) : null;
    }
}