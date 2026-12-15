using System;
using Abp.Dependency;
using Abp.Helpers;
using Newtonsoft.Json;

namespace Abp.Configuration;

public static class ISettingsHelper
{
    /// <summary>
    /// 从指定的 TenantId 中读取配置，如果 TenantId 为 null，则从 Application 中读取
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="tenantId"></param>
    /// <returns></returns>
    public static T GetForTenantOrApplication<T>(int? tenantId) where T : ISettings, new()
    {
        var settingManager = IocManager.Instance.Resolve<ISettingManager>();

        var settings = Activator.CreateInstance<T>();

        foreach (var prop in typeof(T).GetProperties())
        {
            // get properties we can read and write to
            if (!prop.CanRead || !prop.CanWrite)
                continue;

            var key = typeof(T).Name + "." + prop.Name;

            var setting = tenantId == null
                ? settingManager.GetSettingValueForApplication(key)
                : settingManager.GetSettingValueForTenant(key, tenantId.Value);
            if (setting == null)
                continue;

            object value;

            if (!CommonHelper.GetNopCustomTypeConverter(prop.PropertyType).CanConvertFrom(typeof(string)))
            {
                //如果不能转换成 string，将 json 反序列号
                value = JsonConvert.DeserializeObject(setting, prop.PropertyType);

                //continue;
            }
            else
            {
                //如果可以转换成 string
                if (!CommonHelper.GetNopCustomTypeConverter(prop.PropertyType).IsValid(setting))
                    continue;

                value = CommonHelper.GetNopCustomTypeConverter(prop.PropertyType).ConvertFromInvariantString(setting);
            }

            //set property
            prop.SetValue(settings, value, null);
        }

        return settings;
    }
}