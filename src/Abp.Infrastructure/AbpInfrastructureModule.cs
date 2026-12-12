using System.Reflection;
using Abp.AspNetCore.Configuration;
using Abp.Authorization;
using Abp.Configuration;
using Abp.EntityFrameworkCore;
using Abp.EntityFrameworkCore.Configuration;
using Abp.Localization.Dictionaries;
using Abp.Localization.Dictionaries.Xml;
using Abp.Modules;
using Abp.SqlSugar;

namespace Abp
{
    [DependsOn(
        typeof(AbpEntityFrameworkCoreModule),
        typeof(AbpSqlSugarModule)
    )]
    public class AbpInfrastructureModule : AbpModule
    {
        public bool SkipDbContextRegistration { get; set; }

        public override void PreInitialize()
        {
            //https://aspnetboilerplate.com/Pages/Documents/Entity-Framework-Core
            // Configuration.Modules.AbpEfCore().AddDbContext<AbpInfrastructureDbContext>(options => { options.DbContextOptions.UseSqlServer(options.ConnectionString); });

            if (!SkipDbContextRegistration)
            {
                Configuration.Modules.AbpEfCore().AddDbContext<AbpInfrastructureDbContext>(options =>
                {
                    if (options.ExistingConnection != null)
                    {
                        AbpInfrastructureDbContextConfigurer.Configure(options.DbContextOptions, options.ExistingConnection);
                    }
                    else
                    {
                        AbpInfrastructureDbContextConfigurer.Configure(options.DbContextOptions, options.ConnectionString);
                    }
                });
            }

            // Set this setting to true for enabling entity history.
            Configuration.EntityHistory.IsEnabled = false;

            //配置信息
            Configuration.Settings.Providers.Add<InfrastructureSettingProvider>();

            //注册本地化资源
            Configuration.Localization.Sources.Add(
                new DictionaryBasedLocalizationSource(
                    AbpInfrastructureConsts.LocalizationSourceName,
                    new XmlEmbeddedFileLocalizationDictionaryProvider(
                        Assembly.GetExecutingAssembly(),
                        "Abp.Localization.Infrastructure"
                    )
                )
            );

            //注册授权项
            Configuration.Authorization.Providers.Add<InfrastructureAuthorizationProvider>();
        }

        public override void Initialize()
        {
            IocManager.RegisterAssemblyByConvention(Assembly.GetExecutingAssembly());

            //为了使 Abp.Infrastructure 可以去掉 Abp.AspNetCore 的依赖，将注册功能转移到 Abp.Web.Extension中
            Configuration.Modules.AbpAspNetCore()
                .CreateControllersForAppServices(typeof(AbpInfrastructureModule).Assembly, "infrastructure", true);
        }
    }
}
