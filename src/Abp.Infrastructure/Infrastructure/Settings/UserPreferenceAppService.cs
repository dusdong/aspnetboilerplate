using Abp.Application.Services;
using Abp.Authorization;
using Abp.Configuration;
using Abp.Models;
using Abp.Runtime.Session;

namespace Abp.Infrastructure.Settings
{
    [AbpAuthorize]
    public class UserPreferenceAppService : ApplicationService, IUserPreferenceAppService
    {
        public UserSettingModel Get()
        {
            return UserSettingModel.Get();
        }

        public void Set(UserSettingModel settings)
        {
            SettingManager.ChangeSettingForUser(AbpSession.ToUserIdentifier(), InfrastructureSettingName.User.ThemeColor, settings.ThemeColor);

            SettingManager.ChangeSettingForUser(AbpSession.ToUserIdentifier(), InfrastructureSettingName.User.FontSize, settings.FontSize);

            SettingManager.ChangeSettingForUser(AbpSession.ToUserIdentifier(), InfrastructureSettingName.User.PageSize, settings.PageSize.ToString());

            SettingManager.ChangeSettingForUser(AbpSession.ToUserIdentifier(), InfrastructureSettingName.User.DateRange, settings.DateRange);
        }
    }
}
