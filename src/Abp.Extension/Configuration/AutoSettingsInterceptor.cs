using Abp.Runtime.Session;
using Castle.DynamicProxy;

namespace Abp.Configuration;

/// <summary>
/// 定义一个Interceptor用于拦截设置类中属性的get/set方法，在拦截器中注入了ISettingManager及AbpSession用于获取和修改设置，在修改的时候如果scope支持User优先修改用户设置，然后是租户设置，最后是应用设置
/// 自动配置拦截器，用于获取/修改配置值
/// </summary>
public class AutoSettingsInterceptor : IInterceptor
{
    private readonly ISettingManager _settingManager;
    private readonly ISettingDefinitionManager _settingDefinitionManager;
    private readonly IAbpSession _abpSession;

    public AutoSettingsInterceptor(ISettingManager settingManager, ISettingDefinitionManager settingDefinitionManager, IAbpSession abpSession)
    {
        _settingManager = settingManager;
        _settingDefinitionManager = settingDefinitionManager;
        _abpSession = abpSession;
    }

    protected void PostProceed(IInvocation invocation)
    {
        var setFlag = "set_";
        var getFlag = "get_";

        var isSet = invocation.Method.Name.StartsWith(setFlag);
        var isGet = invocation.Method.Name.StartsWith(getFlag);
        //非属性方法不处理
        if (!isSet && !isGet)
            return;

        var pname = invocation.Method.Name.Replace(setFlag, "")
            .Replace(getFlag, "");
        var settingName = AutoSettingsUtils.CreateSettingName(invocation.TargetType, pname);
        //配置 设置
        if (isSet)
        {
            var setting = _settingDefinitionManager.GetSettingDefinition(settingName);
            ChangeSettingValue(setting, invocation.Arguments[0]?.ToString());
        }
        //配置 获取
        else
        {
            var val = _settingManager.GetSettingValue(settingName);

            invocation.ReturnValue = ConvertHelper.ChangeType(val, invocation.Method.ReturnType);
        }
    }

    protected void ChangeSettingValue(SettingDefinition settings, object value)
    {
        var val = value?.ToString();
        if (settings.Scopes.HasFlag(SettingScopes.User) && _abpSession.UserId.HasValue)
        {
            _settingManager.ChangeSettingForUser(_abpSession.ToUserIdentifier(), settings.Name, val);
        }
        else if (settings.Scopes.HasFlag(SettingScopes.Tenant) && _abpSession.TenantId.HasValue)
        {
            _settingManager.ChangeSettingForTenant(_abpSession.TenantId.Value, settings.Name, val);
        }
        else if (settings.Scopes.HasFlag(SettingScopes.Application)
                 || //当设置为 Tenant 且 TenantId 为空时，自动转为 Application 配置
                 (settings.Scopes.HasFlag(SettingScopes.Tenant) && !_abpSession.TenantId.HasValue))
        {
            _settingManager.ChangeSettingForApplication(settings.Name, val);
        }
    }

    public void Intercept(IInvocation invocation)
    {
        invocation.Proceed();
        PostProceed(invocation);
    }
}