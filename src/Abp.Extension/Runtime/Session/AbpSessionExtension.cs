using Abp.Authorization.User;
using Abp.Dependency;
using Abp.MultiTenancy;

namespace Abp.Runtime.Session;

public static class AbpSessionExtension
{
    /// <summary>
    /// 取得用户姓名
    /// </summary>
    /// <param name="session"></param>
    /// <returns></returns>
    /// <exception cref="AbpException"></exception>
    public static string GetUserName(this IAbpSession session)
    {
        if (!session.UserId.HasValue)
        {
            throw new AbpException("Session.UserId is null! Probably, user is not logged in.");
        }

        var abpUserService = IocManager.Instance.Resolve<IAbpUserService>();
        return abpUserService.GetUserNameById(session.UserId);
    }

    /// <summary>
    /// 取得租户名称
    /// </summary>
    /// <param name="session"></param>
    /// <returns></returns>
    /// <exception cref="AbpException"></exception>
    public static string GetTenantName(this IAbpSession session)
    {
        var tenantId = session.GetTenantId();

        var tenantStore = IocManager.Instance.Resolve<ITenantStore>();

        return tenantStore.Find(tenantId).TenancyName;
    }
}