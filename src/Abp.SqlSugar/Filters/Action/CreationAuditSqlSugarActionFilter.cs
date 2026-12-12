using Abp.Configuration.Startup;
using Abp.Domain.Entities;
using Abp.Domain.Entities.Auditing;
using Abp.Extensions;
using Abp.Timing;

namespace Abp.SqlSugar.Filters.Action;

/// <summary>
/// 创建审计操作过滤器
/// </summary>
public class CreationAuditSqlSugarActionFilter : SqlSugarActionFilterBase, ISqlSugarActionFilter
{
    private readonly IMultiTenancyConfig _multiTenancyConfig;

    /// <inheritdoc/>
    public SqlSugarActionFilterType FilterType => SqlSugarActionFilterType.Creation;

    /// <summary>
    /// 构造函数
    /// </summary>
    /// <param name="multiTenancyConfig">多租户配置</param>
    public CreationAuditSqlSugarActionFilter(IMultiTenancyConfig multiTenancyConfig)
    {
        _multiTenancyConfig = multiTenancyConfig;
    }

    /// <inheritdoc/>
    public void ExecuteFilter<TEntity, TPrimaryKey>(TEntity entity) where TEntity : class, IEntity<TPrimaryKey>
    {
        long? userId = GetAuditUserId();

        CheckAndSetId(entity);

        var entityWithCreationTime = entity as IHasCreationTime;
        if (entityWithCreationTime != null)
        {
            if (entityWithCreationTime.CreationTime == default(DateTime))
            {
                entityWithCreationTime.CreationTime = Clock.Now;
            }
        }

        CheckAndSetMustHaveTenantIdProperty(entity);
        CheckAndSetMayHaveTenantIdProperty(entity);

        if (userId.HasValue && entity is ICreationAudited record)
        {
            if (record.CreatorUserId == null)
            {
                if (entity is IMayHaveTenant || entity is IMustHaveTenant)
                {
                    //Sets CreatorUserId only if current user is in same tenant/host with the given entity
                    if (entity is IMayHaveTenant && entity.As<IMayHaveTenant>().TenantId == AbpSession.TenantId ||
                        entity is IMustHaveTenant && entity.As<IMustHaveTenant>().TenantId == AbpSession.TenantId)
                    {
                        record.CreatorUserId = userId;
                    }
                }
                else
                {
                    record.CreatorUserId = userId;
                }
            }
        }

        if (entity is IHasModificationTime)
        {
            entity.As<IHasModificationTime>().LastModificationTime = null;
        }

        if (entity is IModificationAudited)
        {
            var modificationRecord = entity.As<IModificationAudited>();
            modificationRecord.LastModifierUserId = null;
        }
    }

    /// <summary>
    /// 检查并设置 MustHaveTenant 属性
    /// </summary>
    /// <param name="entityAsObj">实体对象</param>
    protected virtual void CheckAndSetMustHaveTenantIdProperty(object entityAsObj)
    {
        //Only set IMustHaveTenant entities
        if (!(entityAsObj is IMustHaveTenant))
        {
            return;
        }

        var entity = entityAsObj.As<IMustHaveTenant>();

        //Don't set if it's already set
        if (entity.TenantId != 0)
        {
            return;
        }

        int? currentTenantId = GetCurrentTenantIdOrNull();

        if (currentTenantId != null)
        {
            entity.TenantId = currentTenantId.Value;
        }
        else
        {
            throw new AbpException("Can not set TenantId to 0 for IMustHaveTenant entities!");
        }
    }

    /// <summary>
    /// 检查并设置 MayHaveTenant 属性
    /// </summary>
    /// <param name="entityAsObj">实体对象</param>
    protected virtual void CheckAndSetMayHaveTenantIdProperty(object entityAsObj)
    {
        //Only set IMayHaveTenant entities
        if (!(entityAsObj is IMayHaveTenant))
        {
            return;
        }

        var entity = entityAsObj.As<IMayHaveTenant>();

        //Don't set if it's already set
        if (entity.TenantId != null)
        {
            return;
        }

        //Only works for single tenant applications
        if (!_multiTenancyConfig?.IsEnabled ?? false)
        {
            return;
        }

        entity.TenantId = GetCurrentTenantIdOrNull();
    }
}
