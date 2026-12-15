using Abp.Configuration.Startup;
using Castle.Core;

namespace Abp.Configuration;

/// <summary>
/// https://www.cnblogs.com/crazyboy/p/12497279.html
/// 注册拦截器，使用了一个Manager来注册，通过传入AbpModule中的Configuration来完成注册
/// </summary>
public class AutoSettingsManager
{
    public static void Initialize(IAbpStartupConfiguration configuration)
    {
        configuration.IocManager.IocContainer.Kernel.ComponentRegistered += (key, handler) =>
        {
            if (typeof(ISettings).IsAssignableFrom(handler.ComponentModel.Implementation))
            {
                handler.ComponentModel.Interceptors.Add(new InterceptorReference(typeof(AutoSettingsInterceptor)));
            }
        };

        //把自动属性的Provider注册
        configuration.Settings.Providers.Add<AutoSettingsProvider>();
    }
}
