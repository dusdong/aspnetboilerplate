using System.Linq;
using Abp.Localization;

namespace Abp.Authorization
{
    public class InfrastructureAuthorizationProvider : AuthorizationProvider
    {
        public override void SetPermissions(IPermissionDefinitionContext context)
        {
            var pages = context.GetPermissionOrNull(InfrastructurePermissions.Pages) ?? context.CreatePermission(InfrastructurePermissions.Pages, L(InfrastructurePermissions.Pages));

            var infrastructure = pages.Children.FirstOrDefault(x => x.Name == InfrastructurePermissions.Pages_Infrastructure) ?? pages.CreateChildPermission(InfrastructurePermissions.Pages_Infrastructure, L(InfrastructurePermissions.Pages_Infrastructure));
        }

        private static ILocalizableString L(string name)
        {
            return new LocalizableString(name, AbpInfrastructureConsts.LocalizationSourceName);
        }
    }
}
