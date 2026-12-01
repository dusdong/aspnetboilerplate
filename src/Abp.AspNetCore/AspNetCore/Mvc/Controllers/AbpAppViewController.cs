using Abp.AspNetCore.Configuration;
using Abp.Auditing;
using Abp.Domain.Uow;
using Abp.Runtime.Validation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Abp.AspNetCore.Mvc.Controllers;

public class AbpAppViewController : AbpController
{
    [DisableAuditing]
    [DisableValidation]
    [UnitOfWork(IsDisabled = true)]
    public ActionResult Load(string viewUrl)
    {
        var options = HttpContext?.RequestServices?.GetService<IOptions<AbpAppViewOptions>>()?.Value;
        if (options?.IsAppViewLoadingEnabled != true ||
            !AbpAppViewPathHelper.TryNormalize(viewUrl, options.AppViewAllowedPathPrefixes, out var viewPath))
        {
            return NotFound();
        }

        return View(viewPath);
    }
}
