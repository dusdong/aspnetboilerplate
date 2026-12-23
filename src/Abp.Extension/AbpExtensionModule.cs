using System;
using System.Reflection;
using Abp.Application.AuditLog;
using Abp.AutoMapper;
using Abp.AutoMapper.Converters;
using Abp.BackgroundWorker;
using Abp.BackgroundWorkerAsync;
using Abp.Configuration;
using Abp.Dependency;
using Abp.Helpers;
using Abp.Modules;
using AutoMapper;

namespace Abp;

[DependsOn(typeof(AbpAutoMapperModule))]
public class AbpExtensionModule : AbpModule
{
    public override void PreInitialize()
    {
        Configuration.Modules.AbpAutoMapper().Configurators.Add(CreateCoreMappings);

        //使用 SettingManagerForTenant 替换默认 SettingManager
        IocManager.RegisterIfNot<ISettingManager, SettingManagerForTenant>();

        //自动配置初始化
        AutoSettingsManager.Initialize(Configuration);
    }

    public override void Initialize()
    {
        // 在预初始化阶段注册组件
        IocManager.Register<IAuditLogArchiveRepository, NullAuditLogArchiveRepository>();

        IocManager.RegisterAssemblyByConvention(Assembly.GetExecutingAssembly());

        // 历史引文（7f0e896ee）：94pm，http://www.cnblogs.com/94pm/p/6803829.html
        // 仅在宿主未选择同步调度代理时提供默认单例。
        IocManager.RegisterIfNot<IBackgroundWorkerProxy, PeriodicWorkerPxoxy>(DependencyLifeStyle.Singleton);

        // 注册异步后台工作者代理
        IocManager.Register<IAsyncBackgroundWorkerProxy, AsyncBackgroundWorkerProxy>(DependencyLifeStyle.Singleton);

        Configuration.Settings.Providers.Add<DateTimeSettingProvider>();
    }

    private void CreateCoreMappings(IMapperConfigurationExpression configuration)
    {
        //注册通用类型转换函数
        configuration.CreateMap<bool, int>().ConvertUsing(new BoolToIntConverter());
        configuration.CreateMap<int, bool>().ConvertUsing(new IntToBoolConverter());
        configuration.CreateMap<bool, string>().ConvertUsing(new BoolToStringConverter());
        configuration.CreateMap<string, bool>().ConvertUsing(new StringToBoolConverter());
        configuration.CreateMap<DateTime, string>().ConvertUsing(new DateTimeToStringConverter());
        configuration.CreateMap<string, DateTime>().ConvertUsing(new StringToDateTimeConverter());
        configuration.CreateMap<DateTime?, string>().ConvertUsing(new DateTimeNullToStringConverter());
        configuration.CreateMap<string, DateTime?>().ConvertUsing(new StringToDateTimeNullConverter());

        //todo:注册时会报错“System.Decimal”类型的表达式不能用于类型“System.Nullable`1[System.Decimal]”的赋值
        //configuration.CreateMap<decimal?, decimal>().ConvertUsing(new DecimalNullToDecimalConverter());
        //configuration.CreateMap<int?, int>().ConvertUsing(new IntNullToIntConverter());
    }
}
