using System;
using Abp.Configuration;
using Abp.Dependency;

namespace Abp.Models
{
    public class UserSettingModel
    {
        public string ThemeColor { get; set; }

        public string FontSize { get; set; }

        public int PageSize { get; set; }

        public string DateRange { get; set; }

        public static UserSettingModel Get()
        {
            var settingManager = IocManager.Instance.Resolve<ISettingManager>();

            return new UserSettingModel
            {
                ThemeColor = settingManager.GetSettingValue(InfrastructureSettingName.User.ThemeColor),
                FontSize = settingManager.GetSettingValue(InfrastructureSettingName.User.FontSize),
                PageSize = Int32.Parse(settingManager.GetSettingValue(InfrastructureSettingName.User.PageSize)),
                DateRange = settingManager.GetSettingValue(InfrastructureSettingName.User.DateRange)
            };
        }
    }

}
