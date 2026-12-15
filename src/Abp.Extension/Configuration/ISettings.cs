using Abp.Dependency;

namespace Abp.Configuration;

/// <summary>
/// 1、定义一个配置的接口来注册拦截器
/// 2、模式是从 AbpSession.TenantId 中获取 租户信息，因此 UnitOfWorkManager.Current.SetTenantId() 功能对此无效
/// 3、缺陷：不能将 具体的Settings类 放入 Controller.Set() 的参数 直接与前台交互，否则，update 时无法接收到修改的值
///         因此，需要放入 Model，作为 Model 的属性
/// 配置类接口，要实现从SettingManager更新/获取数据，请所有属性用virtual标识
/// </summary>
public interface ISettings : ISingletonDependency
{
}