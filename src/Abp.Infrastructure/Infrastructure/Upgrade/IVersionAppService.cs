using System.Collections.Generic;
using Abp.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace Abp.Infrastructure.Upgrade
{
    public interface IVersionAppService : IApplicationService
    {
        [HttpGet]
        List<AppVersion> GetList();

        [HttpGet]
        AppUpdates CheckUpdates(string version);
    }
}
