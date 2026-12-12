using System.Reflection;
using Abp.Dependency;
using Abp.Domain.Entities;
using Abp.Domain.Repositories;
using Abp.Modules;
using Abp.Orm;
using Abp.Reflection.Extensions;
using Abp.SqlSugar.Configuration;
using Castle.Core.Logging;

namespace Abp.SqlSugar;

/// <summary>
/// Abp SqlSugar 模块
/// </summary>
[DependsOn(typeof(AbpKernelModule))]
public class AbpSqlSugarModule : AbpModule
{
    /// <summary>
    /// EF 反射回退实体信息提供者
    /// </summary>
    public IEfReflectionEntityTypeInfoProvider? EfReflectionEntityTypeInfoProvider { get; set; }

    /// <summary>
    /// 预初始化
    /// </summary>
    public override void PreInitialize()
    {
        IocManager.Register<IAbpSqlSugarConfiguration, AbpSqlSugarConfiguration>();
    }

    /// <summary>
    /// 初始化
    /// </summary>
    public override void Initialize()
    {
        IocManager.RegisterAssemblyByConvention(typeof(AbpSqlSugarModule).GetAssembly());

        using (IScopedIocResolver scope = IocManager.CreateScope())
        {
            // 优先使用项目端提供的 ISqlSugarDbContextProvider（推荐方式）
            var dbContextProviders = scope.ResolveAll<ISqlSugarDbContextProvider>();
            if (dbContextProviders.Length > 0)
            {
                foreach (var provider in dbContextProviders)
                {
                    RegisterRepositoriesFromProvider(provider, SqlSugarAutoRepositoryTypes.Default);
                }
            }
            else
            {
                // 回退到通过反射获取 EF Core 的实体信息（兼容旧方式）
                RegisterRepositoriesFromSecondaryOrmRegistrar(scope);
            }
        }
    }

    /// <summary>
    /// 通过 ISqlSugarDbContextProvider 注册仓储（推荐方式）
    /// </summary>
    private void RegisterRepositoriesFromProvider(ISqlSugarDbContextProvider provider, AutoRepositoryTypesAttribute defaultRepositoryTypes)
    {
        var dbContextType = provider.DbContextType;
        var entityTypeInfos = provider.GetEntityTypeInfos();

        AutoRepositoryTypesAttribute autoRepositoryAttr = dbContextType.GetTypeInfo().GetSingleAttributeOrNull<AutoRepositoryTypesAttribute>()
                                                          ?? defaultRepositoryTypes;

        RegisterRepositoriesCore(entityTypeInfos, autoRepositoryAttr);
    }

    /// <summary>
    /// 通过 ISecondaryOrmRegistrar 注册仓储（兼容旧方式，使用反射）
    /// </summary>
    private void RegisterRepositoriesFromSecondaryOrmRegistrar(IScopedIocResolver scope)
    {
        ISecondaryOrmRegistrar[] additionalOrmRegistrars = scope.ResolveAll<ISecondaryOrmRegistrar>();

        foreach (ISecondaryOrmRegistrar registrar in additionalOrmRegistrars)
        {
            if (registrar.OrmContextKey == "EntityFramework" || registrar.OrmContextKey == "EntityFrameworkCore")
            {
                RegisterRepositoriesViaReflection(registrar, SqlSugarAutoRepositoryTypes.Default);
            }
        }
    }

    /// <summary>
    /// 通过反射获取实体信息并注册仓储
    /// </summary>
    private void RegisterRepositoriesViaReflection(ISecondaryOrmRegistrar registrar, AutoRepositoryTypesAttribute defaultRepositoryTypes)
    {
        if (Configuration.Modules.AbpSqlSugar().DisableEfReflectionFallback)
        {
            Logger.Warn("SqlSugar: EF 反射回退已被禁用，请实现 ISqlSugarDbContextProvider 接口。");
            registrar.RegisterRepositories(IocManager, defaultRepositoryTypes);
            return;
        }

        var provider = EfReflectionEntityTypeInfoProvider ?? new EfReflectionEntityTypeInfoProvider();
        if (!provider.TryGetEntityTypeInfos(registrar, out var dbContextType, out var entityTypeInfos))
        {
            Logger.Warn("SqlSugar: 无法通过 EF 反射回退获取实体信息，请实现 ISqlSugarDbContextProvider 接口以获得更好的支持。");
            registrar.RegisterRepositories(IocManager, defaultRepositoryTypes);
            return;
        }

        AutoRepositoryTypesAttribute autoRepositoryAttr = dbContextType.GetTypeInfo().GetSingleAttributeOrNull<AutoRepositoryTypesAttribute>()
                                                          ?? defaultRepositoryTypes;

        RegisterRepositoriesCore(entityTypeInfos, autoRepositoryAttr);
    }

    /// <summary>
    /// 核心仓储注册逻辑
    /// </summary>
    private void RegisterRepositoriesCore(IEnumerable<EntityTypeInfo> entityTypeInfos, AutoRepositoryTypesAttribute autoRepositoryAttr)
    {
        foreach (EntityTypeInfo entityTypeInfo in entityTypeInfos)
        {
            try
            {
                Type primaryKeyType = EntityHelper.GetPrimaryKeyType(entityTypeInfo.EntityType);

                // 注册默认主键类型（int）的仓储
                if (primaryKeyType == typeof(int))
                {
                    RegisterRepository(
                        autoRepositoryAttr.RepositoryInterface.MakeGenericType(entityTypeInfo.EntityType),
                        MakeRepositoryImplementationType(autoRepositoryAttr.RepositoryImplementation, entityTypeInfo)
                    );
                }

                // 注册带主键泛型参数的仓储
                RegisterRepository(
                    autoRepositoryAttr.RepositoryInterfaceWithPrimaryKey.MakeGenericType(entityTypeInfo.EntityType, primaryKeyType),
                    MakeRepositoryImplementationTypeWithPrimaryKey(autoRepositoryAttr.RepositoryImplementationWithPrimaryKey, entityTypeInfo, primaryKeyType)
                );
            }
            catch (Exception)
            {
                // Ignore entities that don't satisfy constraints
            }
        }
    }

    private Type MakeRepositoryImplementationType(Type implType, EntityTypeInfo entityTypeInfo)
    {
        return implType.GetTypeInfo().GetGenericArguments().Length == 1
            ? implType.MakeGenericType(entityTypeInfo.EntityType)
            : implType.MakeGenericType(entityTypeInfo.DeclaringType, entityTypeInfo.EntityType);
    }

    private Type MakeRepositoryImplementationTypeWithPrimaryKey(Type implType, EntityTypeInfo entityTypeInfo, Type primaryKeyType)
    {
        return implType.GetTypeInfo().GetGenericArguments().Length == 2
            ? implType.MakeGenericType(entityTypeInfo.EntityType, primaryKeyType)
            : implType.MakeGenericType(entityTypeInfo.DeclaringType, entityTypeInfo.EntityType, primaryKeyType);
    }

    private void RegisterRepository(Type interfaceType, Type implementationType)
    {
        if (!IocManager.IsRegistered(interfaceType))
        {
            IocManager.Register(interfaceType, implementationType, DependencyLifeStyle.Transient);
        }
    }

}
