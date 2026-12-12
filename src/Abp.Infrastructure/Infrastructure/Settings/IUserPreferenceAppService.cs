using Abp.Application.Services;
using Abp.Models;
using Microsoft.AspNetCore.Mvc;

namespace Abp.Infrastructure.Settings
{
    public interface IUserPreferenceAppService : IApplicationService
    {
        [HttpGet]
        UserSettingModel Get();

        [HttpPost]
        void Set(UserSettingModel settings);
    }
}
