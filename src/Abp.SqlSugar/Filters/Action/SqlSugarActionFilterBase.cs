using System.ComponentModel.DataAnnotations.Schema;
using System.Reflection;
using Abp.Dependency;
using Abp.Domain.Entities;
using Abp.Domain.Uow;
using Abp.Runtime.Session;

namespace Abp.SqlSugar.Filters.Action;

/// <summary>
/// SqlSugar 操作过滤器基类
/// </summary>
public abstract class SqlSugarActionFilterBase : ITransientDependency
{
    /// <summary>
    /// Abp 会话
    /// </summary>
    public IAbpSession AbpSession { get; set; }

    /// <summary>
    /// 当前工作单元提供者
    /// </summary>
    public ICurrentUnitOfWorkProvider CurrentUnitOfWorkProvider { get; set; } = null!;

    /// <summary>
    /// Guid 生成器
    /// </summary>
    public IGuidGenerator GuidGenerator { get; set; }

    /// <summary>
    /// 构造函数
    /// </summary>
    protected SqlSugarActionFilterBase()
    {
        AbpSession = NullAbpSession.Instance;
        GuidGenerator = SequentialGuidGenerator.Instance;
    }

    /// <summary>
    /// 获取审计用户ID
    /// </summary>
    /// <returns>用户ID</returns>
    protected virtual long? GetAuditUserId()
    {
        if (AbpSession.UserId.HasValue && CurrentUnitOfWorkProvider?.Current != null)
        {
            return AbpSession.UserId;
        }

        return null;
    }

    /// <summary>
    /// 检查并设置ID（对于 Guid 类型主键，自动生成）
    /// </summary>
    /// <param name="entityAsObj">实体对象</param>
    protected virtual void CheckAndSetId(object entityAsObj)
    {
        var entity = entityAsObj as IEntity<Guid>;
        if (entity != null && entity.Id == Guid.Empty)
        {
            var entityType = entityAsObj.GetType();
            var idProperty = entityType.GetProperty("Id");
            if (idProperty == null) return;

            var dbGeneratedAttr = idProperty.GetCustomAttribute<DatabaseGeneratedAttribute>();
            if (dbGeneratedAttr == null || dbGeneratedAttr.DatabaseGeneratedOption == DatabaseGeneratedOption.None)
            {
                entity.Id = GuidGenerator.Create();
            }
        }
    }

    /// <summary>
    /// 获取当前租户ID或Null
    /// </summary>
    /// <returns>租户ID</returns>
    protected virtual int? GetCurrentTenantIdOrNull()
    {
        if (CurrentUnitOfWorkProvider?.Current != null)
        {
            return CurrentUnitOfWorkProvider.Current.GetTenantId();
        }

        return AbpSession.TenantId;
    }
}
